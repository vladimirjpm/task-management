
namespace TaskManagement.Api
{
    using Microsoft.Extensions.Caching.Memory;
    using Microsoft.OpenApi.Models;
    using StackExchange.Redis;
    using TaskManagement.Api.Extensions;
    using TaskManagement.Application.Interfaces;
    using TaskManagement.Application.Services;
    using TaskManagement.Infrastructure.Caching;
    using TaskManagement.Infrastructure.Repositories;

    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ── Локальный кэш (живёт в памяти каждого отдельного сервера) ──────────────
            // AddMemoryCache регистрирует IMemoryCache — словарь в оперативной памяти.
            // Каждый инстанс приложения имеет свой независимый кэш.
            builder.Services.AddMemoryCache();

            // ── Подключение к Redis ─────────────────────────────────────────────────────
            // Читаем адрес Redis из appsettings.json → "Redis:ConnectionString".
            // Если строка пустая или Redis недоступен — работаем без него (без паники).
            var redisCs = builder.Configuration["Redis:ConnectionString"];
            IConnectionMultiplexer? redis = null;
            if (!string.IsNullOrWhiteSpace(redisCs))
            {
                try
                {
                    // ConnectionMultiplexer.Connect — устанавливает TCP-соединение с Redis.
                    // Через этот объект потом отправляем и получаем сообщения.
                    redis = ConnectionMultiplexer.Connect(redisCs);
                }
                catch (Exception ex)
                {
                    // Redis не запущен или адрес неверный — логируем и едем дальше.
                    // Приложение будет работать, но без синхронизации кэша между серверами.
                    Console.Error.WriteLine(
                        $"[Redis] Нет соединения с '{redisCs}': {ex.Message}. " +
                        "Синхронизация кэша через pub/sub отключена.");
                }
            }
            // Регистрируем соединение в DI только если оно успешно создано.
            // GetService<IConnectionMultiplexer>() вернёт null — Publisher/Subscriber
            // это проверяют и работают в режиме "без Redis".
            if (redis is not null)
                builder.Services.AddSingleton<IConnectionMultiplexer>(redis);

            // ── ОТПРАВИТЕЛЬ (Publisher) ───────────────────────────────────────────────────
            // RedisCacheInvalidationPublisher — класс, который при изменении данных
            // отправляет сообщение в Redis-канал, чтобы все серверы почистили кэш.
            builder.Services.AddSingleton<ICacheInvalidationPublisher>(sp =>
                new RedisCacheInvalidationPublisher(
                    sp.GetService<IConnectionMultiplexer>(),  // null если Redis не настроен
                    sp.GetRequiredService<ILogger<RedisCacheInvalidationPublisher>>()));

            // ── ПОЛУЧАТЕЛЬ (Subscriber) ───────────────────────────────────────────────────
            // RedisCacheInvalidationSubscriber — фоновый сервис, который всё время слушает
            // Redis-канал. Когда приходит сообщение — чистит локальную память этого сервера.
            // AddHostedService запускает его автоматически при старте приложения.
            builder.Services.AddHostedService<RedisCacheInvalidationSubscriber>(sp =>
                new RedisCacheInvalidationSubscriber(
                    sp.GetService<IConnectionMultiplexer>(),  // null если Redis не настроен
                    sp.GetRequiredService<IMemoryCache>(),
                    sp.GetRequiredService<ILogger<RedisCacheInvalidationSubscriber>>()));

            // ── Репозиторий с кэшированием ────────────────────────────────────────────────
            // Регистрируем InMemoryTaskRepository напрямую (реальное хранилище данных).
            builder.Services.AddSingleton<InMemoryTaskRepository>();
            // ITaskRepository в приложении — это CachingTaskRepository (обёртка с кэшем),
            // которая внутри использует InMemoryTaskRepository для фактического хранения.
            builder.Services.AddSingleton<ITaskRepository>(sp =>
                new CachingTaskRepository(
                    sp.GetRequiredService<InMemoryTaskRepository>(),
                    sp.GetRequiredService<IMemoryCache>(),
                    sp.GetRequiredService<ICacheInvalidationPublisher>(),
                    sp.GetRequiredService<ILogger<CachingTaskRepository>>()));

            // ── Инфраструктура ───────────────────────────────────────────────────────────
            builder.Services.AddControllers();
            builder.Services.AddScoped<ITaskService, TaskService>();
            builder.Services.AddEndpointsApiExplorer();

            // ── Swagger с кнопкой Authorize ──────────────────────────────────────────────
            builder.Services.AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name         = "Authorization",
                    Type         = SecuritySchemeType.Http,
                    Scheme       = "bearer",
                    BearerFormat = "JWT",
                    In           = ParameterLocation.Header,
                    Description  = "Вставьте токен из POST /api/auth/token"
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id   = "Bearer"
                            }
                        },
                        []
                    }
                });
            });

            // ── Безопасность: каждый вызов = один метод ──────────────────────────────────
            builder.Services.AddAppAuthentication(builder.Configuration); // JWT схемы по микросервисам
            builder.Services.AddAppAuthorization();                        // Политики scope/role

            // ── Pipeline ─────────────────────────────────────────────────────────────────
            var app = builder.Build();

            app.UseSwagger();
            app.UseSwaggerUI();
            app.UseHttpsRedirection();
            app.UseAuthentication(); // ← до UseAuthorization
            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }
    }
}
