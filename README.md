# VerificationHub

Учебное приложение для проверки физических лиц и компаний.

[Общая GitHub Wiki проекта](https://github.com/xardascl/VerificationHub/wiki) содержит требования, технические решения, тесткейсы и планы релизов.

Для запуска PostgreSQL и демонстрации API KYC см. [инструкцию демо](https://github.com/xardascl/VerificationHub/wiki/KycDemo).

## Локальный запуск

Для демо нужны Docker Desktop, Docker Compose и соседний каталог [VerificationHub.Frontend](https://github.com/xardascl/VerificationHub.Frontend). Из корня backend в PowerShell

```powershell
if (-not (Test-Path -LiteralPath .env)) {
    "POSTGRES_PASSWORD=$([guid]::NewGuid().ToString('N'))" | Set-Content -Encoding ascii .env
}
docker compose up --build -d --wait
```

Откройте http://localhost:3000 для просмотра списка и http://localhost:5080/swagger для создания заявки. Остановка выполняется командой `docker compose down`. Файл `.env` хранится локально и исключён из Git.

Для разработки и запуска тестов требуется .NET 10 SDK. Стартовый проект в IDE — `VerificationHub.Host`. Для [запуска без Docker](https://github.com/xardascl/VerificationHub/wiki/BackendKyc) доступно хранилище в памяти.

```powershell
dotnet build
dotnet test
```

Для полного набора тестов нужен Docker Engine. Настройка подключения к PostgreSQL и запуск API описаны в Wiki.
