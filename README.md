# VerificationHub

Учебное приложение для проверки физических лиц и компаний.

[Общая GitHub Wiki проекта](https://github.com/xardascl/VerificationHub/wiki) содержит требования, технические решения, тесткейсы и планы релизов.

Для запуска PostgreSQL и демонстрации API KYC см. [инструкцию Swagger](https://github.com/xardascl/VerificationHub/wiki/BackendKyc).

## Локальный запуск

Требуется .NET 10 SDK. Из корня проекта

```powershell
dotnet build
dotnet test
```

Для полного набора тестов нужен Docker Engine. Настройка подключения к PostgreSQL и запуск API описаны в Wiki.
