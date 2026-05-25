namespace TaskManagement.Api.Extensions
{
    public static class AuthorizationExtensions
    {
        /// <summary>
        /// Регистрирует политики авторизации для всех микросервисов.
        ///
        /// Политики — второй рубеж (после audience):
        ///   scope  — что клиент может делать (read / write)
        ///   role   — кем является пользователь (Teacher и т.д.)
        ///
        /// Как масштабировать:
        ///   Добавить новый микросервис = добавить группу политик в секцию // MICROSERVICE: Xxx
        ///   Контроллер вешает [Authorize(AuthenticationSchemes="XxxScheme", Policy="XxxRead")]
        /// </summary>
        public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                // ── MICROSERVICE: Students ───────────────────────────────────────────────
                // Достигается только если токен прошёл StudentsScheme (audience=students-api)
                options.AddPolicy("StudentsRead",  p => p.RequireClaim("scope", "students.read"));
                options.AddPolicy("StudentsWrite", p => p.RequireClaim("scope", "students.write"));

                // ── MICROSERVICE: Teachers ───────────────────────────────────────────────
                // Достигается только если токен прошёл TeachersScheme (audience=teachers-api)
                options.AddPolicy("TeachersRead",  p => p.RequireClaim("scope", "teachers.read"));
                options.AddPolicy("TeachersWrite", p => p.RequireClaim("scope", "teachers.write"));

                // Комбинированная политика: нужен scope=teachers.read И role=Teacher
                options.AddPolicy("TeachersFullAccess", p =>
                {
                    p.RequireClaim("scope", "teachers.read");
                    p.RequireRole("Teacher");
                });

                // ── MICROSERVICE: Courses (пример расширения) ────────────────────────────
                // options.AddPolicy("CoursesRead",  p => p.RequireClaim("scope", "courses.read"));
                // options.AddPolicy("CoursesWrite", p => p.RequireClaim("scope", "courses.write"));
            });

            return services;
        }
    }
}
