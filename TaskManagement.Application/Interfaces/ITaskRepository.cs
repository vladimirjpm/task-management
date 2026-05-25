using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Interfaces
{
    public interface ITaskRepository
    {
        Task<IReadOnlyCollection<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        Task AddAsync(TaskItem taskItem, CancellationToken cancellationToken = default);

        Task UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken = default);

        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
