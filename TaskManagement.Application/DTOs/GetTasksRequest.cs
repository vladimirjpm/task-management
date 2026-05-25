using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs
{
    /// <summary>
    /// Описывает параметры запроса для получения списка задач:
    /// пагинацию, фильтрацию, поиск и сортировку.
    /// Находится в Application, потому что это контракт прикладного сценария чтения списка задач.
    /// </summary>
    public class GetTasksRequest
    {
        private const int MaxPageSize = 100;

        private int _pageNumber = 1;
        private int _pageSize = 10;

        public int PageNumber
        {
            get => _pageNumber;
            set => _pageNumber = value < 1 ? 1 : value;
        }

        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value < 1 ? 10 : Math.Min(value, MaxPageSize);
        }

        public TaskItemStatus? Status { get; set; }

        public string? Search { get; set; }

        public string SortDirection { get; set; } = "desc";
    }
}
