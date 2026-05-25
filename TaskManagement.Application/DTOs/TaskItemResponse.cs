using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs
{
    /// <summary>
    /// Содержит данные задачи, которые прикладной слой возвращает наружу.
    /// Находится в проекте Application, потому что формирует стабильный контракт ответа
    /// для API и изолирует внешний слой от прямой выдачи доменной сущности.
    /// </summary>
    public class TaskItemResponse
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public TaskItemStatus Status { get; set; }

        public string Priority { get; set; } = string.Empty;

        public DateTimeOffset? DueDate { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }

        public Guid CreatedByUserId { get; set; }
    }
}
