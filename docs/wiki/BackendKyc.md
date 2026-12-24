# Backend: заявки KYC

## Техническое решение

API остаётся в одном ASP.NET Core приложении. Маршруты и проверка входных данных находятся в `Kyc/VerificationCaseEndpoints.cs`. Сущность создаёт идентификатор и начальный статус `Draft`. Репозиторий использует EF Core и PostgreSQL. Отдельная реализация в памяти предназначена для демонстрации в Development и HTTP-тестов. Данные в ней исчезают при остановке приложения.

Контракт `POST /verification-cases` принимает `firstName`, `lastName`, `patronymic` (необязательно), `dateOfBirth` в формате YYYY-MM-DD. Имена обрезаются по краям, длина каждого до 100 символов. Пустое отчество считается отсутствующим. Дата обязательна, не может быть в будущем по UTC. При успехе ответ 201 содержит `id` и заголовок Location. Ошибки полей возвращают 400 с Problem Details.

`GET /verification-cases/{id}` возвращает 200 с данными, идентификатором и статусом либо 404 для неизвестного идентификатора. Некорректный формат GUID не соответствует маршруту и даёт 404.

## Демонстрация без Docker

Из корня проекта в PowerShell

```powershell
dotnet run --project src/VerificationHub.Api --no-launch-profile -- --environment=Development --Storage:UseInMemory=true --urls=http://localhost:5080
```

Откройте [Swagger UI](http://localhost:5080/swagger). Создайте заявку с синтетическими данными и передайте полученный ID в GET.

## PostgreSQL

Нужны Docker Engine и .NET 10. Укажите локальный пароль в переменной окружения текущего сеанса и запустите PostgreSQL.

```powershell
$env:POSTGRES_PASSWORD = [guid]::NewGuid().ToString("N")
docker compose config --quiet
docker compose up -d --wait postgres
$env:ConnectionStrings__VerificationHub = "Host=localhost;Port=5432;Database=verificationhub;Username=verificationhub;Password=$env:POSTGRES_PASSWORD"
$env:Database__ApplyMigrations = "true"
dotnet run --project src/VerificationHub.Api --no-launch-profile -- --environment=Development --urls=http://localhost:5080
```

Миграции применяются при старте только при явном включении `Database:ApplyMigrations`. Для общей среды согласуйте отдельный шаг применения миграций. Строку подключения передавайте через защищённую конфигурацию. Не добавляйте пароль в Git.

Для остановки базы используйте `docker compose down`. Именованный том сохраняет данные. Удаление тома уничтожит локальные данные.

## Проверки и ограничения

`dotnet build` и `dotnet test` выполняются из корня решения. HTTP-тесты используют память. Проверки PostgreSQL требуют доступного Docker Engine. Swagger доступен в Development. Авторизация и защита персональных данных потребуются перед использованием вне учебного окружения. Используйте синтетические данные.
