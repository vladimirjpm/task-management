# =============================================================================
# Stage 1: build — компилируем всё solution
# .NET: dotnet publish -c Release
# =============================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Копируем только .csproj файлы первыми — чтобы слой restore кэшировался.
# Если код изменился, но зависимости нет — restore не перегоняется.
COPY TaskManagement.Api/TaskManagement.Api.csproj               TaskManagement.Api/
COPY TaskManagement.Application/TaskManagement.Application.csproj TaskManagement.Application/
COPY TaskManagement.Domain/TaskManagement.Domain.csproj         TaskManagement.Domain/
COPY TaskManagement.Infrastructure/TaskManagement.Infrastructure.csproj TaskManagement.Infrastructure/

RUN dotnet restore TaskManagement.Api/TaskManagement.Api.csproj

# Копируем весь исходный код и публикуем
COPY . .
RUN dotnet publish TaskManagement.Api/TaskManagement.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# =============================================================================
# Stage 2: runtime — минимальный образ только для запуска
# .NET: aspnet — это runtime без SDK (~100MB вместо ~800MB для sdk)
# =============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Порт, на котором слушает Kestrel внутри контейнера
EXPOSE 8080

# Копируем только артефакты публикации — без исходников и SDK
COPY --from=build /app/publish .

# Точка входа — запуск API
# .NET: аналог запуска через `dotnet TaskManagement.Api.dll`
ENTRYPOINT ["dotnet", "TaskManagement.Api.dll"]
