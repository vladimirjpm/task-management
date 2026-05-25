using TaskManagement.Domain.Enums;

namespace TaskManagement.Domain.Entities
{
    /// <summary>
    /// Представляет основную доменную сущность задачи.
    /// Находится в проекте Domain, потому что описывает бизнес-данные,
    /// от которых зависят остальные слои приложения.
    /// </summary>
    public class TaskItem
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
