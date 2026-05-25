using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace TaskManagement.Infrastructure.Caching;

// ──────────────────────────────────────────────────────────────────────────────
// Этот класс — ПОЛУЧАТЕЛЬ (подписчик) сообщений из Redis.
//
// Он работает в фоне всё время, пока запущен сервер. Как только кто-то
// (Publisher) отправит сообщение в канал Redis, этот класс его получит
// и очистит локальный кэш на ЭТОМ сервере.
//
// Аналогия: ты подписался на групповой чат. Когда кто-то пишет туда —
// ты получаешь уведомление и реагируешь на него.
//
// BackgroundService — базовый класс .NET для долгоживущих фоновых задач.
// ──────────────────────────────────────────────────────────────────────────────
public sealed class RedisCacheInvalidationSubscriber : BackgroundService
{
    // Соединение с Redis. null — если Redis не настроен, тогда просто не стартуем.
    private readonly IConnectionMultiplexer? _redis;

    // Локальный кэш этого сервера, который нужно чистить при получении сообщения.
    private readonly IMemoryCache _cache;
    private readonly ILogger<RedisCacheInvalidationSubscriber> _logger;

    public RedisCacheInvalidationSubscriber(
        IConnectionMultiplexer? redis,
        IMemoryCache cache,
        ILogger<RedisCacheInvalidationSubscriber> logger)
    {
        _redis  = redis;
        _cache  = cache;
        _logger = logger;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Этот метод запускается автоматически при старте приложения.
    // Именно здесь мы ПОДПИСЫВАЕМСЯ на канал Redis — говорим:
    // "когда в канал придёт сообщение, вызови метод HandleMessage".
    //
    // После подписки метод "засыпает" (Task.Delay бесконечно) и ждёт,
    // пока приложение не остановится. Redis сам вызывает HandleMessage
    // в фоне при каждом новом сообщении.
    // ──────────────────────────────────────────────────────────────────────────
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Если Redis не настроен — не стартуем, это нормальная ситуация.
        if (_redis is null)
        {
            _logger.LogInformation(
                "Redis не настроен — подписчик инвалидации кэша не запущен.");
            return;
        }

        try
        {
            // GetSubscriber() — получаем объект для работы с pub/sub в Redis.
            var subscriber = _redis.GetSubscriber();

            // SubscribeAsync — ПОДПИСЫВАЕМСЯ на канал.
            // Второй аргумент — лямбда (колбэк): что делать при получении сообщения.
            // "_" — это название канала, нам оно не нужно, поэтому игнорируем.
            // "value" — само сообщение ("all" или "task:{guid}").
            await subscriber.SubscribeAsync(
                RedisChannel.Literal(RedisCacheInvalidationPublisher.Channel),
                (_, value) => HandleMessage(value));

            _logger.LogInformation(
                "Подписались на канал Redis '{Channel}' для инвалидации кэша.",
                RedisCacheInvalidationPublisher.Channel);

            // Бесконечно ждём остановки приложения.
            // Всё обрабатывается в HandleMessage — этот поток просто "дежурит".
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Штатное завершение — приложение остановлено, исключение ожидаемо.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Критическая ошибка в подписчике кэша. " +
                "Инвалидация через Redis отключена на этом инстансе.");
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Этот метод ПОЛУЧАЕТ и ОБРАБАТЫВАЕТ входящее сообщение из Redis.
    //
    // Вызывается автоматически библиотекой StackExchange.Redis каждый раз,
    // когда Publisher отправляет что-то в канал.
    //
    // Что делает:
    //   "all"          → полностью очищает весь локальный кэш этого сервера
    //   "task:{guid}"  → удаляет из кэша одну задачу и список всех задач
    // ──────────────────────────────────────────────────────────────────────────
    private void HandleMessage(RedisValue value)
    {
        // Преобразуем входящее значение Redis в строку.
        var message = (string?)value;
        if (string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            if (message == "all")
            {
                // Получили команду "очисти всё" — например, добавили новую задачу.
                // Compact(1.0) — удаляет 100% записей из IMemoryCache за один вызов.
                // Это быстрее, чем удалять каждый ключ по отдельности.
                // Fallback: удаляем только ключ списка для нестандартных реализаций.
                if (_cache is MemoryCache mc)
                    mc.Compact(1.0);
                else
                    _cache.Remove(CachingTaskRepository.AllTasksKey);

                _logger.LogDebug("Локальный кэш полностью очищен по команде Redis 'all'.");
            }
            else if (message.StartsWith("task:", StringComparison.Ordinal)
                     && Guid.TryParse(message[5..], out var taskId))
            {
                // Получили команду "очисти конкретную задачу" — например, её изменили.
                // Удаляем из кэша запись по ID задачи и список всех задач,
                // потому что список тоже устарел (в нём старая версия этой задачи).
                _cache.Remove(CachingTaskRepository.TaskKey(taskId));
                _cache.Remove(CachingTaskRepository.AllTasksKey);

                _logger.LogDebug(
                    "Из локального кэша удалена задача '{TaskId}' по команде Redis.", taskId);
            }
            else
            {
                _logger.LogWarning(
                    "Получено неизвестное сообщение инвалидации: '{Message}'", message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Ошибка при обработке сообщения инвалидации '{Message}'", message);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Этот метод вызывается при ОСТАНОВКЕ приложения.
    // Здесь мы корректно ОТПИСЫВАЕМСЯ от канала Redis —
    // говорим ему: "больше не присылай нам сообщения".
    // Это освобождает ресурсы и предотвращает лишний трафик.
    // ──────────────────────────────────────────────────────────────────────────
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_redis is not null)
        {
            try
            {
                // GetSubscriber() — снова берём объект pub/sub.
                var subscriber = _redis.GetSubscriber();

                // UnsubscribeAsync — ОТПИСЫВАЕМСЯ от канала.
                // После этого Redis перестанет отправлять нам сообщения.
                await subscriber.UnsubscribeAsync(
                    RedisChannel.Literal(RedisCacheInvalidationPublisher.Channel));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ошибка при отписке от канала Redis во время остановки.");
            }
        }

        // Вызываем базовый StopAsync — он корректно завершает BackgroundService.
        await base.StopAsync(cancellationToken);
    }
}
