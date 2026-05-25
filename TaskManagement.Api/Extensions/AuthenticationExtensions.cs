using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace TaskManagement.Api.Extensions
{
    public static class AuthenticationExtensions
    {
        /// <summary>
        /// Регистрирует JWT-схемы для каждого микросервиса.
        ///
        /// Каждая схема принимает ТОЛЬКО свой audience — это первый рубеж изоляции:
        ///   StudentsScheme → audience=students-api
        ///   TeachersScheme → audience=teachers-api
        ///
        /// Как масштабировать:
        ///   Добавить новый микросервис = добавить один блок .AddJwtBearer("XxxScheme", ...)
        ///   + секцию XxxService:Audience в appsettings.json
        ///   + контроллер с [Authorize(AuthenticationSchemes = "XxxScheme")]
        /// </summary>
        public static IServiceCollection AddAppAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var jwtKey    = configuration["Jwt:Key"]!;
            var issuer    = configuration["Jwt:Issuer"]!;
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

            services.AddAuthentication()

                // MICROSERVICE: Students — принимает ТОЛЬКО audience=students-api
                .AddJwtBearer("StudentsScheme", options =>
                    options.TokenValidationParameters = BuildTokenParams(
                        issuer, configuration["StudentsService:Audience"]!, signingKey))

                // MICROSERVICE: Teachers — принимает ТОЛЬКО audience=teachers-api
                .AddJwtBearer("TeachersScheme", options =>
                    options.TokenValidationParameters = BuildTokenParams(
                        issuer, configuration["TeachersService:Audience"]!, signingKey));

            // --- Добавить новый микросервис: ---
            // .AddJwtBearer("CoursesScheme", options =>
            //     options.TokenValidationParameters = BuildTokenParams(
            //         issuer, configuration["CoursesService:Audience"]!, signingKey));

            return services;
        }

        // Общие параметры валидации — один источник истины для всех схем
        private static TokenValidationParameters BuildTokenParams(
            string issuer, string audience, SymmetricSecurityKey signingKey) => new()
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = issuer,
            ValidAudience            = audience,
            IssuerSigningKey         = signingKey
        };
    }
}
