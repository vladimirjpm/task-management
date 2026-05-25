using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Api.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    /// <summary>
    /// Предоставляет HTTP endpoints для работы с задачами.
    /// Находится в проекте Api, потому что этот слой отвечает за прием HTTP-запросов,
    /// вызов прикладного слоя и возврат HTTP-ответов.
    /// </summary>
    public class TasksController : ControllerBase
    {
        private readonly ITaskService _taskService;

        public TasksController(ITaskService taskService)
        {
            _taskService = taskService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<TaskItemResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<TaskItemResponse>>> GetTasks([FromQuery] GetTasksRequest request, CancellationToken cancellationToken)
        {
            var result = await _taskService.GetTasksAsync(request, cancellationToken);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TaskItemResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TaskItemResponse>> GetTask(Guid id, CancellationToken cancellationToken)
        {
            var task = await _taskService.GetTaskByIdAsync(id, cancellationToken);
            if (task is null)
            {
                return NotFound();
            }

            return Ok(task);
        }

        [HttpPost]
        [ProducesResponseType(typeof(TaskItemResponse), StatusCodes.Status201Created)]
        public async Task<ActionResult<TaskItemResponse>> CreateTask([FromBody] CreateTaskItemRequest request, CancellationToken cancellationToken)
        {
            var task = await _taskService.CreateTaskAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(TaskItemResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TaskItemResponse>> UpdateTask([FromRoute] Guid id, [FromBody] UpdateTaskItemRequest request, CancellationToken cancellationToken)
        {
            var task = await _taskService.UpdateTaskAsync(id, request, cancellationToken);
            if (task is null)
            {
                return NotFound();
            }

            return Ok(task);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteTask(Guid id, CancellationToken cancellationToken)
        {
            var deleted = await _taskService.DeleteTaskAsync(id, cancellationToken);
            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}
