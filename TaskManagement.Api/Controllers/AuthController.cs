using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace TaskManagement.Api.Controllers
{
    /// <summary>
    /// DEMO: контроллер выдачи JWT токенов.
    ///
    /// В реальном проекте токены выдаёт отдельный Identity Server
    /// (Keycloak, Duende IdentityServer и т.д.).
    ///
    /// Ключевая идея разделения микросервисов:
    ///   — student-client  получает audience=students-api  → не пройдёт в TeachersController
    ///   — teacher-client  получает audience=teachers-api  → не пройдёт в StudentsController
    ///   — scope уточняет уровень доступа внутри микросервиса (read / write)
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    public class AuthController(IConfiguration configuration) : ControllerBase
    {
        /// <summary>
        /// Выдаёт JWT токен для нужного демо-клиента.
        ///
        /// Доступные clientId (см. appsettings.json → DemoClients):
        ///   "student-client"  → audience: students-api | scope: students.read
        ///   "teacher-client"  → audience: teachers-api | scope: teachers.read  | role: Teacher
        ///   "admin-client"    → audience: teachers-api | scope: teachers.write | role: Teacher
        ///
        /// Сценарии проверки в Swagger:
        ///   1. student-client → GET /api/students       → 200 ✅
        ///   2. student-client → GET /api/teachers       → 401 ❌ (неверный audience)
        ///   3. teacher-client → GET /api/teachers       → 200 ✅
        ///   4. teacher-client → POST /api/teachers      → 403 ❌ (нет scope teachers.write)
        ///   5. teacher-client → GET /api/teachers/sensitive → 200 ✅ (scope + role совпали)
        ///   6. admin-client   → GET /api/teachers/sensitive → 403 ❌ (нет scope teachers.read)
        /// </summary>
        [HttpPost("token")]
        [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public IActionResult GetToken([FromBody] TokenRequest request)
        {
            // --- Ищем клиента в конфиге (students / teachers) ---
            var clientSection = configuration.GetSection($"DemoClients:{request.ClientId}");
            if (!clientSection.Exists())
                return BadRequest(
                    $"Неизвестный clientId '{request.ClientId}'. " +
                    "Доступны: student-client, teacher-client, admin-client");

            // audience — главный рубеж между микросервисами:
            // токен students-api физически не принимается teachers-api и наоборот
            var audience = clientSection["Audience"]!;
            var scope    = clientSection["Scope"]!;
            var role     = clientSection["Role"]; // null у student-client

            var jwtKey  = configuration["Jwt:Key"]!;
            var issuer  = configuration["Jwt:Issuer"]!;
            var expires = DateTime.UtcNow.AddMinutes(
                configuration.GetValue<int>("Jwt:ExpireMinutes"));

            // --- Формируем claims токена ---
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, request.ClientId),
                new("scope", scope),                           // MICROSERVICE: Students/Teachers — уровень доступа
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            // MICROSERVICE: Teachers — роль добавляется только teacher-client / admin-client
            if (!string.IsNullOrEmpty(role))
                claims.Add(new Claim(ClaimTypes.Role, role));

            var key         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer:             issuer,
                audience:           audience, // students-api ИЛИ teachers-api
                claims:             claims,
                expires:            expires,
                signingCredentials: credentials);

            return Ok(new TokenResponse(
                AccessToken: new JwtSecurityTokenHandler().WriteToken(token),
                Audience:    audience, // подсказка: к какому микросервису подойдёт токен
                Scope:       scope,    // подсказка: какие методы доступны
                Role:        role ?? "нет"
            ));
        }
    }

    // --- DTO запроса/ответа ---
    public record TokenRequest(string ClientId);

    public record TokenResponse(
        string AccessToken,
        string Audience, // сразу видно — для какого микросервиса выдан токен
        string Scope,    // сразу видно — какой уровень доступа
        string Role      // роль (Teacher / нет)
    );
}
