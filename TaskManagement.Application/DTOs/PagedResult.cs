namespace TaskManagement.Application.DTOs
{
    /// <summary>
    /// Представляет универсальный ответ со страницей данных и метаданными пагинации.
    /// Размещен в проекте Application, потому что переиспользуется прикладными сценариями
    /// и не относится к конкретной инфраструктуре или доменной сущности.
    /// </summary>
    public class PagedResult<T>
    {
        public IReadOnlyCollection<T> Items { get; set; } = [];

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public int TotalPages { get; set; }
    }
}
