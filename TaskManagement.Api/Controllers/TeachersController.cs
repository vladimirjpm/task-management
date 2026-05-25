using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskManagement.Api.Controllers
{
    /// <summary>
    /// MICROSERVICE: Teachers
    ///
    /// Симулирует микросервис учителей.
    ///
    /// [РУБЕЖ 1 — audience] Все методы используют AuthenticationSchemes="TeachersScheme".
    /// TeachersScheme валидирует ТОЛЬКО токены с audience="teachers-api".
    /// Если передать токен student-client (audience=students-api)
    /// → JWT middleware отклонит его немедленно → 401, до проверки политик.
    ///
    /// [РУБЕЖ 2 — scope + role] После прохождения audience проверяется Policy:
    ///   TeachersRead       — scope: teachers.read               → teacher-client проходит
    ///   TeachersWrite      — scope: teachers.write              → admin-client проходит
    ///   TeachersFullAccess — scope: teachers.read + role:Teacher → только teacher-client
    /// </summary>
    [ApiController]
    [Route("api/teachers")]
    // MICROSERVICE: Teachers — блокирует все токены с audience != teachers-api → 401
    [Authorize(AuthenticationSchemes = "TeachersScheme")]
    public class TeachersController : ControllerBase
    {
        // --- MICROSERVICE: Teachers — GET список ---
        // Кто проходит:  teacher-client (audience=teachers-api, scope=teachers.read) → 200
        //                admin-client   (audience=teachers-api, scope=teachers.write) → 403 (нет read)
        // student-client (audience=students-api) → 401 — TeachersScheme отклоняет на уровне JWT
        [HttpGet]
        [Authorize(AuthenticationSchemes = "TeachersScheme", Policy = "TeachersRead")]
        [ProducesResponseType(typeof(IEnumerable<TeacherDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // чужой audience или нет токена
        [ProducesResponseType(StatusCodes.Status403Forbidden)]    // правильный audience, но не тот scope
        public IActionResult GetTeachers()
        {
            // В реальном проекте:
            //var teachers = await _context.Teachers
            //    .AsNoTracking()                   // только чтение — EF не отслеживает изменения
            //    .Select(t => new TeacherDto(t.Id, t.Name, t.Email, t.Subject))
            //    .ToListAsync();                   // SQL: SELECT Id, Name, Email, Subject FROM Teachers

            var teachers = new[]
            {
                new TeacherDto(Guid.NewGuid(), "Анна Смирнова", "anna@teachers.edu", "Математика"),
                new TeacherDto(Guid.NewGuid(), "Пётр Козлов",   "petr@teachers.edu", "Физика")
            };
            return Ok(teachers);
        }

        // --- MICROSERVICE: Teachers — GET один учитель ---
        // Кто проходит:  teacher-client → 200
        // student-client → 401 (TeachersScheme отвергает audience=students-api)
        // admin-client   → 403 (audience верный, но нет scope teachers.read)
        [HttpGet("{id:guid}")]
        [Authorize(AuthenticationSchemes = "TeachersScheme", Policy = "TeachersRead")]
        [ProducesResponseType(typeof(TeacherDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // чужой audience или нет токена
        [ProducesResponseType(StatusCodes.Status403Forbidden)]    // правильный audience, но не тот scope
        public IActionResult GetTeacher(Guid id)
        {
            // В реальном проекте:
            //var teacher = await _context.Teachers
            //    .AsNoTracking()
            //    .FirstOrDefaultAsync(t => t.Id == id); // SQL: SELECT ... WHERE Id = @id
            //if (teacher is null) return NotFound();
            //return Ok(new TeacherDto(teacher.Id, teacher.Name, teacher.Email, teacher.Subject));

            return Ok(new TeacherDto(id, "Анна Смирнова", "anna@teachers.edu", "Математика"));
        }

        // --- MICROSERVICE: Teachers — GET sensitive data ---
        // Комбинированная политика TeachersFullAccess: нужен scope=teachers.read И role=Teacher
        // Кто проходит:  teacher-client (scope=teachers.read + role=Teacher) → 200
        // admin-client   (scope=teachers.write — не read)  → 403
        // student-client (audience=students-api)           → 401
        [HttpGet("sensitive")]
        [Authorize(AuthenticationSchemes = "TeachersScheme", Policy = "TeachersFullAccess")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // чужой audience или нет токена
        [ProducesResponseType(StatusCodes.Status403Forbidden)]    // нет нужного scope или роли
        public IActionResult GetSensitiveData()
        {
            return Ok("Конфиденциальные данные: только Teacher с scope=teachers.read");
        }

        // --- MICROSERVICE: Teachers — POST ---
        // Кто проходит:  admin-client (scope=teachers.write + role=Teacher) → 201
        // teacher-client (scope=teachers.read — не write) → 403
        // student-client (audience=students-api)          → 401
        [HttpPost]
        [Authorize(AuthenticationSchemes = "TeachersScheme", Policy = "TeachersWrite")]
        [ProducesResponseType(typeof(TeacherDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // чужой audience или нет токена
        [ProducesResponseType(StatusCodes.Status403Forbidden)]    // teacher-client имеет только teachers.read
        public IActionResult CreateTeacher([FromBody] CreateTeacherDto dto)
        {
            var created = new TeacherDto(Guid.NewGuid(), dto.Name, dto.Email, dto.Subject);

            // В реальном проекте:
            //var entity = new Teacher { Id = created.Id, Name = dto.Name, Email = dto.Email, Subject = dto.Subject };
            //_context.Teachers.Add(entity);        // EF начинает отслеживать новую сущность
            //await _context.SaveChangesAsync();    // SQL: INSERT INTO Teachers VALUES (...)

            return CreatedAtAction(nameof(GetTeacher), new { id = created.Id }, created);
        }
    }

    // --- MICROSERVICE: Teachers — DTO ---
    public record TeacherDto(Guid Id, string Name, string Email, string Subject);
    public record CreateTeacherDto(string Name, string Email, string Subject);
}
