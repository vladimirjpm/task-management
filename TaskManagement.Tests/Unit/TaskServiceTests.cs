using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Services;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Tests.Unit
{
    /// <summary>
    /// Содержит unit-тесты для проверки прикладной логики сервиса задач.
    /// Находится в проекте Tests, потому что тестовый код должен быть отделен
    /// от production-кода и проверять его поведение независимо.
    /// </summary>
    public class TaskServiceTests
    {
        [Fact]
        public async Task GetTasksAsync_AppliesFilteringSearchSortingAndPagination()
        {
            var repository = new FakeTaskRepository(
                new TaskItem
                {
                    Id = Guid.NewGuid(),
                    Title = "API integration",
                    Description = "First",
                    Status = TaskItemStatus.New,
                    Priority = "High",
                    CreatedAt = new DateTimeOffset(2024, 1, 10, 0, 0, 0, TimeSpan.Zero),
                    UpdatedAt = new DateTimeOffset(2024, 1, 10, 0, 0, 0, TimeSpan.Zero),
                    CreatedByUserId = Guid.NewGuid()
                },
                new TaskItem
                {
                    Id = Guid.NewGuid(),
                    Title = "API docs",
                    Description = "Second",
                    Status = TaskItemStatus.New,
                    Priority = "Medium",
                    CreatedAt = new DateTimeOffset(2024, 1, 5, 0, 0, 0, TimeSpan.Zero),
                    UpdatedAt = new DateTimeOffset(2024, 1, 5, 0, 0, 0, TimeSpan.Zero),
                    CreatedByUserId = Guid.NewGuid()
                },
                new TaskItem
                {
                    Id = Guid.NewGuid(),
                    Title = "Frontend polish",
                    Description = "Third",
                    Status = TaskItemStatus.Done,
                    Priority = "Low",
                    CreatedAt = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    UpdatedAt = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    CreatedByUserId = Guid.NewGuid()
                });

            var service = new TaskService(repository);

            var result = await service.GetTasksAsync(new GetTasksRequest
            {
                Status = TaskItemStatus.New,
                Search = "api",
                SortDirection = "asc",
                PageNumber = 1,
                PageSize = 1
            });

            Assert.Single(result.Items);
            Assert.Equal(2, result.TotalCount);
            Assert.Equal(2, result.TotalPages);
            Assert.Equal("API docs", result.Items.Single().Title);
        }

        [Fact]
        public async Task CreateTaskAsync_CreatesTaskWithNewStatus()
        {
            var repository = new FakeTaskRepository();
            var service = new TaskService(repository);
            var userId = Guid.NewGuid();

            var created = await service.CreateTaskAsync(new CreateTaskItemRequest
            {
                Title = "  New task  ",
                Description = "  Description  ",
                Priority = " High ",
                DueDate = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
                CreatedByUserId = userId
            });

            var stored = await repository.GetByIdAsync(created.Id);

            Assert.NotNull(stored);
            Assert.Equal(TaskItemStatus.New, created.Status);
            Assert.Equal("New task", created.Title);
            Assert.Equal("Description", created.Description);
            Assert.Equal("High", created.Priority);
            Assert.Equal(userId, created.CreatedByUserId);
        }

        private sealed class FakeTaskRepository : ITaskRepository
        {
            private readonly List<TaskItem> _tasks;

            public FakeTaskRepository(params TaskItem[] tasks)
            {
                _tasks = tasks.Select(Clone).ToList();
            }

            public Task<IReadOnlyCollection<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default)
            {
                return Task.FromResult<IReadOnlyCollection<TaskItem>>(_tasks.Select(Clone).ToArray());
            }

            public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_tasks.Where(task => task.Id == id).Select(Clone).SingleOrDefault());
            }

            public Task AddAsync(TaskItem taskItem, CancellationToken cancellationToken = default)
            {
                _tasks.Add(Clone(taskItem));
                return Task.CompletedTask;
            }

            public Task UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken = default)
            {
                var index = _tasks.FindIndex(task => task.Id == taskItem.Id);
                if (index >= 0)
                {
                    _tasks[index] = Clone(taskItem);
                }

                return Task.CompletedTask;
            }

            public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
            {
                _tasks.RemoveAll(task => task.Id == id);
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
}
