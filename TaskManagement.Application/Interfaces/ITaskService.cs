using TaskManagement.Application.DTOs;

namespace TaskManagement.Application.Interfaces
{
    public interface ITaskService
    {
        Task<PagedResult<TaskItemResponse>> GetTasksAsync(GetTasksRequest request, CancellationToken cancellationToken = default);

        Task<TaskItemResponse?> GetTaskByIdAsync(Guid id, CancellationToken cancellationToken = default);

        Task<TaskItemResponse> CreateTaskAsync(CreateTaskItemRequest request, CancellationToken cancellationToken = default);

        Task<TaskItemResponse?> UpdateTaskAsync(Guid id, UpdateTaskItemRequest request, CancellationToken cancellationToken = default);

        Task<bool> DeleteTaskAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
