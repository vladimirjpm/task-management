using System.Collections.Concurrent;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Repositories
{
    /// <summary>
    /// Хранит задачи в памяти процесса и реализует доступ к данным без базы данных.
    /// Находится в проекте Infrastructure, потому что отвечает за технический способ хранения,
    /// а не за бизнес-правила или API-контракты.
    /// </summary>
    public class InMemoryTaskRepository : ITaskRepository
    {
        private readonly ConcurrentDictionary<Guid, TaskItem> _tasks = new();

        public Task<IReadOnlyCollection<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<TaskItem> tasks = _tasks.Values
                .Select(Clone)
                .ToArray();

            return Task.FromResult(tasks);
        }

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var found = _tasks.TryGetValue(id, out var taskItem)
                ? Clone(taskItem)
                : null;

            return Task.FromResult(found);
        }

        public Task AddAsync(TaskItem taskItem, CancellationToken cancellationToken = default)
        {
            _tasks[taskItem.Id] = Clone(taskItem);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken = default)
        {
            _tasks[taskItem.Id] = Clone(taskItem);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _tasks.TryRemove(id, out _);
            return Task.CompletedTask;
        }

        private static TaskItem Clone(TaskItem taskItem)
        {
            return new TaskItem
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
