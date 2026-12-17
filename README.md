# VerificationHub

Учебное приложение для проверки физических лиц и компаний.

## Локальный запуск

Требуется .NET 10 SDK. Из корня проекта

```powershell
dotnet build
dotnet test
dotnet run --project src/VerificationHub.Api
```

При запуске с профилем HTTP откройте http://localhost:5170/health.
