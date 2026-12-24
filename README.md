# VerificationHub

Учебное приложение для проверки физических лиц и компаний.

[Общая GitHub Wiki проекта](https://github.com/xardascl/VerificationHub/wiki) содержит требования, технические решения, тесткейсы и планы релизов.

Для запуска PostgreSQL и демонстрации API KYC см. [инструкцию Swagger](https://github.com/xardascl/VerificationHub/wiki/BackendKyc).

## Локальный запуск

Для демо нужны Docker Desktop и Docker Compose. Из корня проекта в PowerShell

```powershell
if (-not (Test-Path -LiteralPath .env)) {
    "POSTGRES_PASSWORD=$([guid]::NewGuid().ToString('N'))" | Set-Content -Encoding ascii .env
}
docker compose up --build -d --wait
```

Откройте http://localhost:5080/swagger. Остановка выполняется командой `docker compose down`. Файл `.env` хранится локально и исключён из Git.

Для разработки и запуска тестов требуется .NET 10 SDK

```powershell
dotnet build
dotnet test
```

Для полного набора тестов нужен Docker Engine. Настройка подключения к PostgreSQL и запуск API описаны в Wiki.
