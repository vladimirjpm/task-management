namespace TaskManagement.Application.Interfaces;

public interface ICacheInvalidationPublisher
{
    /// <summary>
    /// Отправляет сообщение об инвалидации кэша всем запущенным инстансам.
    /// "all" — очистить весь кэш; "task:{guid}" — очистить конкретную задачу и список.
    /// Реализации не должны бросать исключения — ошибки брокера проглатываются молча.
    /// </summary>
    Task PublishAsync(string message, CancellationToken cancellationToken = default);
}
