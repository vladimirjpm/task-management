# Copilot Instructions

## User Preferences
- Пользователь предпочитает получать ответы на русском языке.
- The project uses a centralized date format constant defined in `Swimm.Parser\Services\ParserConstants.cs` as `public const string DateFormat = "dd/MM/yyyy"`. All parsers should reference `ParserConstants.DateFormat` instead of hardcoding the date format string.

## API Documentation
- For the server-side, maintain up-to-date instructions: when modifying or adding APIs, update `Swimm.API\wwwroot\admin\api.html`. 
- When changing the structure of `GET /api/admin/db-schema`, update `Swimm.API\wwwroot\admin\db.html`.
