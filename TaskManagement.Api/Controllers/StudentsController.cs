using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskManagement.Api.Controllers
{
    /// <summary>
    /// MICROSERVICE: Students
    ///
    /// Симулирует микросервис студентов.
    ///
    /// [РУБЕЖ 1 — audience] Все методы используют AuthenticationSchemes="StudentsScheme".
    /// StudentsScheme валидирует ТОЛЬКО токены с audience="students-api".
    /// Если передать токен teacher-client или admin-client (audience=teachers-api)
    /// → JWT middleware отклонит его немедленно → 401, до проверки политик.
    ///
    /// [РУБЕЖ 2 — scope] После прохождения audience проверяется Policy:
    ///   StudentsRead  — scope: students.read  → student-client проходит
    ///   StudentsWrite — scope: students.write → нет такого DemoClient → всегда 403
    /// </summary>
    [ApiController]
    [Route("api/students")]
    // MICROSERVICE: Students — блокирует все токены с audience != students-api → 401
    [Authorize(AuthenticationSchemes = "StudentsScheme")]
    public class StudentsController : ControllerBase
    {
        // --- MICROSERVICE: Students — GET список ---
        // Кто проходит:  student-client (audience=students-api, scope=students.read) → 200
        // teacher-client (audience=teachers-api) → 401 — StudentsScheme отклоняет на уровне JWT
        // admin-client   (audience=teachers-api) → 401 — StudentsScheme отклоняет на уровне JWT
        [HttpGet]
        [Authorize(AuthenticationSchemes = "StudentsScheme", Policy = "StudentsRead")]
        [ProducesResponseType(typeof(IEnumerable<StudentDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // чужой audience или нет токена
        [ProducesResponseType(StatusCodes.Status403Forbidden)]    // правильный audience, но не тот scope
        public IActionResult GetStudents()
        {
            // В реальном проекте:
            //var students = await _context.Students
            //    .AsNoTracking()                  // только чтение — EF не отслеживает изменения
            //    .Select(s => new StudentDto(s.Id, s.Name, s.Email))
            //    .ToListAsync();                  // SQL: SELECT Id, Name, Email FROM Students

            var students = new[]
            {
                new StudentDto(Guid.NewGuid(), "Иван Иванов",   "ivan@students.edu"),
                new StudentDto(Guid.NewGuid(), "Мария Петрова", "maria@students.edu")
            };
            return Ok(students);
        }

        // --- MICROSERVICE: Students — GET один студент ---
        // Кто проходит:  student-client → 200
        // teacher-client / admin-client → 401 (StudentsScheme отвергает audience=teachers-api)
        [HttpGet("{id:guid}")]
        [Authorize(AuthenticationSchemes = "StudentsScheme", Policy = "StudentsRead")]
        [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // чужой audience или нет токена
        [ProducesResponseType(StatusCodes.Status403Forbidden)]    // правильный audience, но не тот scope
        public IActionResult GetStudent(Guid id)
        {
            // В реальном проекте:
            //var student = await _context.Students
            //    .AsNoTracking()
            //    .FirstOrDefaultAsync(s => s.Id == id); // SQL: SELECT ... WHERE Id = @id
            //if (student is null) return NotFound();
            //return Ok(new StudentDto(student.Id, student.Name, student.Email));

            return Ok(new StudentDto(id, "Иван Иванов", "ivan@students.edu"));
        }

        // --- MICROSERVICE: Students — POST (нужен scope: students.write) ---
        // Кто проходит:  нет такого DemoClient → всегда 403 при правильном audience
        // teacher-client / admin-client → 401 (StudentsScheme отвергает audience=teachers-api)
        [HttpPost]
        [Authorize(AuthenticationSchemes = "StudentsScheme", Policy = "StudentsWrite")]
        [ProducesResponseType(typeof(StudentDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // чужой audience или нет токена
        [ProducesResponseType(StatusCodes.Status403Forbidden)]    // student-client имеет только students.read
        public IActionResult CreateStudent([FromBody] CreateStudentDto dto)
        {
            var created = new StudentDto(Guid.NewGuid(), dto.Name, dto.Email);

            // В реальном проекте:
            //var entity = new Student { Id = created.Id, Name = dto.Name, Email = dto.Email };
            //_context.Students.Add(entity);        // EF начинает отслеживать новую сущность
            //await _context.SaveChangesAsync();    // SQL: INSERT INTO Students VALUES (...)

            return CreatedAtAction(nameof(GetStudent), new { id = created.Id }, created);
        }
    }

    // --- MICROSERVICE: Students — DTO ---
    public record StudentDto(Guid Id, string Name, string Email);
    public record CreateStudentDto(string Name, string Email);
}
