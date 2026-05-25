using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Services
{
    /// <summary>
    /// Реализует прикладные сценарии работы с задачами:
    /// создание, чтение, обновление, удаление и получение списка.
    /// Находится в проекте Application, потому что именно этот слой координирует бизнес-операции
    /// и связывает контракты, DTO и репозитории.
    /// </summary>
    public class TaskService : ITaskService
    {
        private readonly ITaskRepository _taskRepository;

        public TaskService(ITaskRepository taskRepository)
        {
            _taskRepository = taskRepository;
        }

        public async Task<PagedResult<TaskItemResponse>> GetTasksAsync(GetTasksRequest request, CancellationToken cancellationToken = default)
        {
            var tasks = await _taskRepository.GetAllAsync(cancellationToken);
            var query = tasks.AsQueryable();

            if (request.Status.HasValue)
            {
                query = query.Where(task => task.Status == request.Status.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                query = query.Where(task => task.Title.Contains(request.Search, StringComparison.OrdinalIgnoreCase));
            }

            query = string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderBy(task => task.CreatedAt)
                : query.OrderByDescending(task => task.CreatedAt);

            var totalCount = query.Count();
            var items = query
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(MapToResponse)
                .ToArray();

            return new PagedResult<TaskItemResponse>
            {
                Items = items,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = totalCount,
                TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)request.PageSize)
            };
        }

        public async Task<TaskItemResponse?> GetTaskByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var taskItem = await _taskRepository.GetByIdAsync(id, cancellationToken);
            return taskItem is null ? null : MapToResponse(taskItem);
        }

        public async Task<TaskItemResponse> CreateTaskAsync(CreateTaskItemRequest request, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            var taskItem = new TaskItem
            {
                Id = Guid.NewGuid(),
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                Status = TaskItemStatus.New,
                Priority = request.Priority.Trim(),
                DueDate = request.DueDate,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedByUserId = request.CreatedByUserId
            };

            await _taskRepository.AddAsync(taskItem, cancellationToken);

            return MapToResponse(taskItem);
        }

        public async Task<TaskItemResponse?> UpdateTaskAsync(Guid id, UpdateTaskItemRequest request, CancellationToken cancellationToken = default)
        {
            var taskItem = await _taskRepository.GetByIdAsync(id, cancellationToken);
            if (taskItem is null)
            {
                return null;
            }

            taskItem.Title = request.Title.Trim();
            taskItem.Description = request.Description?.Trim();
            taskItem.Status = request.Status;
            taskItem.Priority = request.Priority.Trim();
            taskItem.DueDate = request.DueDate;
            taskItem.UpdatedAt = DateTimeOffset.UtcNow;

            await _taskRepository.UpdateAsync(taskItem, cancellationToken);

            return MapToResponse(taskItem);
        }

        public async Task<bool> DeleteTaskAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var taskItem = await _taskRepository.GetByIdAsync(id, cancellationToken);
            if (taskItem is null)
            {
                return false;
            }

            await _taskRepository.DeleteAsync(id, cancellationToken);
            return true;
        }

        private static TaskItemResponse MapToResponse(TaskItem taskItem)
        {
            return new TaskItemResponse
            {
                Id = taskItem.Id,
                Title = taskItem.Title,
                Description = taskItem.Description,
                Status = taskItem.Status,
                Priority = taskItem.Priority,
                DueDate = taskItem.DueDate,
                CreatedAt = taskItem.CreatedAt,
                UpdatedAt = taskItem.UpdatedAt,
                CreatedByUserId = taskItem.CreatedByUserId
            };
        }
    }
}
