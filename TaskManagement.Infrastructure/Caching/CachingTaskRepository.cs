using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Caching;

// ──────────────────────────────────────────────────────────────────────────────
// Этот класс — "умная обёртка" над обычным репозиторием задач.
//
// Как работает кэширование здесь:
//   1. Запрос на чтение приходит сначала сюда.
//   2. Смотрим — есть ли результат в памяти (IMemoryCache)?
//      ДА  → возвращаем сразу, без обращения к хранилищу (быстро).
//      НЕТ → идём в хранилище, сохраняем результат в памяти, возвращаем.
//   3. При любом изменении данных (добавление / обновление / удаление):
//      — удаляем устаревшие записи из локальной памяти,
//      — отправляем сообщение в Redis, чтобы все остальные серверы
//        тоже удалили устаревшее у себя.
// ──────────────────────────────────────────────────────────────────────────────
public sealed class CachingTaskRepository : ITaskRepository
{
    // Ключи для хранения данных в памяти.
    // По этим строкам IMemoryCache понимает, что искать.
    public const string AllTasksKey = "tasks:all";                     // ключ для списка всех задач
    public static string TaskKey(Guid id) => $"tasks:{id}";           // ключ для одной задачи по ID

    // Как долго хранить данные в памяти:
    // SlidingExpiration  — сбрасывает таймер при каждом обращении (5 минут без обращений → удалить)
    // AbsoluteExpiration — жёсткий потолок: удалить в любом случае через 10 минут
    private static readonly TimeSpan SlidingExpiration  = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan AbsoluteExpiration = TimeSpan.FromMinutes(10);

    private readonly ITaskRepository             _inner;      // настоящее хранилище данных
    private readonly IMemoryCache                _cache;      // локальная память этого сервера
    private readonly ICacheInvalidationPublisher _publisher;  // отправщик сообщений в Redis
    private readonly ILogger<CachingTaskRepository> _logger;

    public CachingTaskRepository(
        ITaskRepository                 inner,
        IMemoryCache                    cache,
        ICacheInvalidationPublisher     publisher,
        ILogger<CachingTaskRepository>  logger)
    {
        _inner     = inner;
        _cache     = cache;
        _publisher = publisher;
        _logger    = logger;
    }

    // ── Чтение ────────────────────────────────────────────────────────────────

    // Возвращает все задачи. Сначала ищет в памяти, при промахе — в хранилище.
    public async Task<IReadOnlyCollection<TaskItem>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        // Пробуем найти список задач в памяти по ключу "tasks:all".
        if (_cache.TryGetValue(AllTasksKey, out IReadOnlyCollection<TaskItem>? cached) && cached is not null)
        {
            _logger.LogDebug("Cache HIT: {Key}", AllTasksKey);
            return cached; // нашли в памяти — отдаём сразу, хранилище не трогаем
        }

        // В памяти нет — идём в хранилище.
        _logger.LogDebug("Cache MISS: {Key}", AllTasksKey);
        var tasks = await _inner.GetAllAsync(cancellationToken);

        // Сохраняем результат в памяти, чтобы следующий запрос был быстрым.
        _cache.Set(AllTasksKey, tasks, new MemoryCacheEntryOptions
        {
            SlidingExpiration               = SlidingExpiration,
            AbsoluteExpirationRelativeToNow = AbsoluteExpiration
        });

        return tasks;
    }

    // Возвращает одну задачу по ID. Та же логика: сначала память, потом хранилище.
    public async Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var key = TaskKey(id); // например: "tasks:3fa85f64-..."

        if (_cache.TryGetValue(key, out TaskItem? cached))
        {
            _logger.LogDebug("Cache HIT: {Key}", key);
            return cached;
        }

        _logger.LogDebug("Cache MISS: {Key}", key);
        var task = await _inner.GetByIdAsync(id, cancellationToken);

        if (task is not null)
        {
            // Кэшируем только если задача существует. null не кэшируем —
            // если задачу скоро создадут, она должна сразу появиться.
            _cache.Set(key, task, new MemoryCacheEntryOptions
            {
                SlidingExpiration               = SlidingExpiration,
                AbsoluteExpirationRelativeToNow = AbsoluteExpiration
            });
        }

        return task;
    }

    // ── Запись ────────────────────────────────────────────────────────────────

    // Добавляет новую задачу. После сохранения — чистит кэш на всех серверах.
    public async Task AddAsync(TaskItem taskItem, CancellationToken cancellationToken = default)
    {
        // Сначала сохраняем в настоящее хранилище.
        await _inner.AddAsync(taskItem, cancellationToken);

        // Новая задача инвалидирует список; локально прогреваем запись по ID.
        // Удаляем старый список из памяти (он теперь неполный — без новой задачи).
        _cache.Remove(AllTasksKey);
        // Сразу кладём новую задачу в память по её ID (прогрев кэша).
        _cache.Set(TaskKey(taskItem.Id), taskItem, new MemoryCacheEntryOptions
        {
            SlidingExpiration               = SlidingExpiration,
            AbsoluteExpirationRelativeToNow = AbsoluteExpiration
        });

        // Другие инстансы не знают новый ID — рассылаем "all" для очистки их списков.
        // Отправляем в Redis сообщение "all" — все подписанные серверы
        // получат его и удалят свой локальный список задач.
        await _publisher.PublishAsync("all", cancellationToken);
    }

    // Обновляет задачу. После сохранения — чистит кэш этой задачи на всех серверах.
    public async Task UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken = default)
    {
        await _inner.UpdateAsync(taskItem, cancellationToken);

        // Удаляем из локальной памяти: и список, и саму задачу (оба устарели).
        _cache.Remove(AllTasksKey);
        _cache.Remove(TaskKey(taskItem.Id));

        // Отправляем в Redis сообщение "task:{id}" — все серверы удалят
        // эту задачу и список из своей памяти, и при следующем запросе
        // возьмут свежие данные из хранилища.
        await _publisher.PublishAsync($"task:{taskItem.Id}", cancellationToken);
    }

    // Удаляет задачу. После удаления — чистит кэш на всех серверах.
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _inner.DeleteAsync(id, cancellationToken);

        // Удаляем из локальной памяти (задачи больше не существует).
        _cache.Remove(AllTasksKey);
        _cache.Remove(TaskKey(id));

        // Отправляем в Redis сообщение об удалении — все серверы вычистят
        // эту задачу из своей памяти, чтобы не отдавать несуществующую задачу.
        await _publisher.PublishAsync($"task:{id}", cancellationToken);
    }
}
