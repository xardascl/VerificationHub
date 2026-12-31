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

Откройте [реестр](http://localhost:3000) и нажмите «Новая заявка». Для сверки используйте [синтетический образец](tests/Fixtures/synthetic-ocr.png) и [данные из инструкции](https://github.com/xardascl/VerificationHub/wiki/KycDemo). Авторизации нет, файлы сохраняются в локальной БД. Не загружайте реальные документы. Tesseract входит в образ API.

[Swagger](http://localhost:5080/swagger) доступен для проверки API. Остановка выполняется командой `docker compose down`. Файл `.env` хранится локально и исключён из Git.

Для проверки пагинации в локальном Compose можно добавить 200 синтетических заявок. Повторный запуск пропускает ранее добавленные записи.

```powershell
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
Get-Content -Raw -Encoding UTF8 scripts/seed-kyc.sql | docker compose exec -T -e PGCLIENTENCODING=UTF8 postgres psql -v ON_ERROR_STOP=1 -U verificationhub -d verificationhub
```

Для [проверки навигации и фильтров](https://github.com/xardascl/VerificationHub/wiki/KycDemo) найдите `Демо` в поле ФИО. В Swagger выполните `POST /verification-cases/search` с телом `{}` для первой страницы. Обновляйте API и фронтенд вместе. В [версии 2.0.0](https://github.com/xardascl/VerificationHub/wiki/KycList) клиент отправляет JSON `SearchQuery` и получает объект страницы.

Для разработки и запуска тестов требуется .NET 10 SDK. Стартовый проект в IDE — `VerificationHub.Host`. Для [запуска без Docker](https://github.com/xardascl/VerificationHub/wiki/BackendKyc) доступно хранилище в памяти.

```powershell
dotnet build
dotnet test
```

Для полного набора тестов нужен Docker Engine. Настройка подключения к PostgreSQL и запуск API описаны в Wiki.
