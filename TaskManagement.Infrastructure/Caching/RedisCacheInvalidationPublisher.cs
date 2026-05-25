using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Infrastructure.Caching;

// ──────────────────────────────────────────────────────────────────────────────
// Этот класс — ОТПРАВИТЕЛЬ сообщений в Redis.
//
// Представь Redis как доску объявлений. На ней есть "каналы" — как темы на
// форуме. Этот класс пишет объявление на доску: "очистите кэш!".
// Все серверы, которые подписаны на этот канал, увидят объявление и очистятся.
//
// Аналогия: ты пишешь сообщение в групповой чат. Все участники его получают.
// ──────────────────────────────────────────────────────────────────────────────
public sealed class RedisCacheInvalidationPublisher : ICacheInvalidationPublisher
{
    // Название канала в Redis, в который мы будем писать сообщения.
    // Все подписчики слушают именно этот канал.
    public const string Channel = "cache:tasks:invalidate";

    // Соединение с Redis-сервером. Может быть null — если Redis не запущен,
    // работаем без него (приложение не упадёт, просто не будет рассылки).
    private readonly IConnectionMultiplexer? _redis;
    private readonly ILogger<RedisCacheInvalidationPublisher> _logger;

    public RedisCacheInvalidationPublisher(
        IConnectionMultiplexer? redis,
        ILogger<RedisCacheInvalidationPublisher> logger)
    {
        _redis  = redis;
        _logger = logger;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Этот метод ОТПРАВЛЯЕТ сообщение в Redis-канал.
    //
    // Вызывается каждый раз, когда данные изменились (добавили, обновили,
    // удалили задачу). Он говорит всем остальным серверам: "данные поменялись,
    // почистите свой локальный кэш".
    //
    // Параметр message — что именно отправляем:
    //   "all"          → очистить весь кэш (например, при добавлении задачи)
    //   "task:{guid}"  → очистить только одну конкретную задачу
    // ──────────────────────────────────────────────────────────────────────────
    public async Task PublishAsync(string message, CancellationToken cancellationToken = default)
    {
        // Если Redis недоступен — молча пропускаем отправку.
        // Запись в базу уже прошла, просто другие серверы не узнают об изменении.
        if (_redis is null || !_redis.IsConnected)
        {
            _logger.LogDebug(
                "Redis недоступен — пропускаем отправку сообщения '{Message}'", message);
            return;
        }

        try
        {
            // GetSubscriber() — получаем объект, через который можно
            // публиковать сообщения или подписываться на каналы.
            var subscriber = _redis.GetSubscriber();

            // PublishAsync — ОТПРАВЛЯЕМ сообщение в канал.
            // Все, кто подписан на Channel, мгновенно получат это сообщение.
            await subscriber.PublishAsync(RedisChannel.Literal(Channel), message);

            _logger.LogDebug(
                "Отправлено сообщение инвалидации '{Message}' → канал '{Channel}'",
                message, Channel);
        }
        catch (Exception ex)
        {
            // Если Redis упал прямо во время отправки — не бросаем исключение выше.
            // Операция записи уже завершилась успешно, это некритичная ошибка.
            _logger.LogWarning(ex,
                "Не удалось отправить сообщение '{Message}' в Redis. " +
                "Кэш на других серверах может временно устареть.", message);
        }
    }
}
