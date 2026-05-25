using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Application.DTOs
{
    /// <summary>
    /// Описывает данные, которые API принимает при изменении существующей задачи.
    /// Размещен в проекте Application, потому что задает контракт входных данных
    /// для use case обновления и не должен храниться в Domain или Infrastructure.
    /// </summary>
    public class UpdateTaskItemRequest
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Required]
        [EnumDataType(typeof(TaskManagement.Domain.Enums.TaskItemStatus))]
        public TaskManagement.Domain.Enums.TaskItemStatus Status { get; set; }

        [Required]
        [MaxLength(50)]
        public string Priority { get; set; } = string.Empty;

        public DateTimeOffset? DueDate { get; set; }
    }
}
