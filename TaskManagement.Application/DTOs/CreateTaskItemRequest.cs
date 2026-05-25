using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Application.DTOs
{
    /// <summary>
    /// Описывает данные, которые API принимает при создании задачи.
    /// Находится в проекте Application, потому что используется для передачи данных
    /// между API и прикладной логикой без прямой зависимости от доменной модели.
    /// </summary>
    public class CreateTaskItemRequest
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Required]
        [MaxLength(50)]
        public string Priority { get; set; } = string.Empty;

        public DateTimeOffset? DueDate { get; set; }

        public Guid CreatedByUserId { get; set; }
    }
}
