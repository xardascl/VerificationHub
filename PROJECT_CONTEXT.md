# VerificationHub — контекст проекта

Состояние на 31 декабря 2026 года. Правила совместной работы описаны в [AGENTS.md](AGENTS.md).

## Текущая итерация

- [Фича #15](https://github.com/xardascl/VerificationHub/issues/15) — мастер создания заявки из реестра, паспортные данные, загрузка документа и сверка с анкетой. В трёх репозиториях подготовлены ветки `codex/kyc-passport-wizard`.
- Задачи команды — [BE #16](https://github.com/xardascl/VerificationHub/issues/16), [FE #5](https://github.com/xardascl/VerificationHub.Frontend/issues/5), [QA #17](https://github.com/xardascl/VerificationHub/issues/17) и [DevOps #18](https://github.com/xardascl/VerificationHub/issues/18).
- BA зафиксировал [требования](https://github.com/xardascl/VerificationHub/wiki/KycWizardRequirements). BE и FE согласовали [OpenAPI 2.1.0](https://github.com/xardascl/VerificationHub.Contracts/pull/3) до начала параллельной реализации. [Техническое решение](https://github.com/xardascl/VerificationHub/wiki/KycWizard) · [Проверки](https://github.com/xardascl/VerificationHub/wiki/KycWizardQa) · [Демо](https://github.com/xardascl/VerificationHub/wiki/KycDemo).
- Мастер сохраняет анкету и один JPEG или PNG в локальном PostgreSQL до запуска OCR. Миграция `AddPassportDocuments` добавляет связанную таблицу. Старые черновики и создание без документа через JSON сохранены.
- Из `PendingDocumentCheck` автоматическая сверка переводит заявку в `DocumentVerified` либо `NeedsCorrection`. Исправление возвращает ту же заявку на проверку. При недоступности OCR повторяется проверка сохранённых данных.
- В образе API используется Tesseract с языками rus и eng. Распознаются подписанные поля на читаемом изображении. Подлинность не устанавливается. Доступ без авторизации, для локального запуска использовать только синтетические данные. Роли и подтверждение оператором отложены.
- По поручению Андрея к карточке заявки по клику на ФИО переходить только после завершения первой задачи.

## Завершённая итерация

- [Фича #10](https://github.com/xardascl/VerificationHub/issues/10) и все четыре подзадачи завершены. Контракт, бэкенд и фронтенд объединены с `main`. Все пять обсуждений в PR #14 закрыты. [ТЗ BA](https://github.com/xardascl/VerificationHub/wiki/KycListRequirements) · [Решение](https://github.com/xardascl/VerificationHub/wiki/KycList) · [Проверки](https://github.com/xardascl/VerificationHub/wiki/KycListQa).
- По [контракту 2.0.0](https://github.com/xardascl/VerificationHub.Contracts/pull/2) ответ списка содержит `items`, `totalCount`, `page`, `pageSize`. Изменение несовместимо с клиентом, ожидающим массив. Для демо используйте `main` API и [интерфейса](https://github.com/xardascl/VerificationHub.Frontend/pull/4) вместе.
- В [PR #14](https://github.com/xardascl/VerificationHub/pull/14) поиск перенесён с GET списка на `POST /verification-cases/search`. Это общий подход для страниц со списками. Клиент `searchList` в `src/api/list.ts` отправляет JSON `SearchQuery` с массивами `sort`, `filter` и объектом `paging`. Тело `{}` выбирает первую страницу из 10 элементов с настройками по умолчанию. Создание и чтение по ID прежние.
- В `VerificationHub.Common.Abstractions/SearchQuery` находятся модель запроса, связанные типы и интерфейсы. Валидатор, сервис и оба репозитория используют `SearchQuery`. При пустом `Sort` сервис KYC задаёт `createdAt DESC`. `SearchQueryPipeline` применяет фильтры по И и ключи сортировки по порядку, дополняя их `Id DESC`. Без сортировки общий механизм использует только ID. [Схема зависимостей](https://github.com/xardascl/VerificationHub/wiki/BackendKyc).
- В UI добавлен статус (все или `Draft`), выбор 10, 20, 50, 100 строк, переход по страницам и диапазон результатов. В локальной базе к 4 заявкам добавлено 200 синтетических, повторный запуск `scripts/seed-kyc.sql` не создаёт дублей. Инструкция в [Wiki](https://github.com/xardascl/VerificationHub/wiki/KycDemo).
- В Linux прошли 106 тестов API и общих компонентов, 6 проверок с PostgreSQL и 8 тестов фронтенда. В Compose проверены Swagger, 17 сценариев до и после замены GET на POST и обход всех 204 записей для каждого размера страницы. После слияния проверки `main` бэкенда и фронтенда прошли. [Коммиты и результаты CI](https://github.com/xardascl/VerificationHub/wiki/DeliveryPlan).

## Предыдущая итерация

- [Список заявок KYC](https://github.com/xardascl/VerificationHub/issues/4) завершён. У фичи и всех четырёх подзадач статус `Done`. После слияния [PR бэкенда #8](https://github.com/xardascl/VerificationHub/pull/8) и [PR фронтенда #2](https://github.com/xardascl/VerificationHub.Frontend/pull/2) проверки обеих веток `main` прошли. Для демо используйте `main` обоих репозиториев.
- В [VerificationHub.Contracts](https://github.com/xardascl/VerificationHub.Contracts) BE ведёт отдельный OpenAPI YAML для каждой сущности или процесса. После слияния [PR #1](https://github.com/xardascl/VerificationHub.Contracts/pull/1) в `main` создание, чтение и список заявок описаны в `openapi/Kyc/VerificationCase.yaml`, а `GET /health` — в `openapi/Health.yaml`. [Правила согласования API](https://github.com/xardascl/VerificationHub/wiki/ApiCollaboration).
- [ТЗ на список](https://github.com/xardascl/VerificationHub/wiki/KycListRequirements) уточнил BA. Поиск сопоставляет начала отдельных слов по порядку «Фамилия Имя Отчество». Слова можно пропускать. Для `Example Anna Testovna` подходят `Ex Anna` и `Ex Tes`. Запросы `Anna Ex` и `xam` эту запись не находят.
- Сортировка работает по `createdAt`. Для старых записей без даты миграция устанавливает Unix epoch, который UI показывает как «Дата неизвестна». Новые заявки получают UTC-время.
- Compose запускает frontend, API и PostgreSQL. Интерфейс доступен на http://localhost:3000, создание заявок выполняется в Swagger на http://localhost:5080/swagger.
- Точка входа, конфигурация и регистрация зависимостей находятся в `VerificationHub.Host`. Для запуска из IDE выберите этот проект. Команды Compose и порты прежние.
- Библиотека `VerificationHub.Api` ссылается только на `VerificationHub.BusinessLogic.Abstractions`. В `Interfaces` находятся интерфейсы сервиса и валидатора, в `Models` — запрос создания и ответы. Реализации находятся в `VerificationHub.BusinessLogic/Kyc`.
- `VerificationHub.Persistence.Abstractions` содержит интерфейс репозитория, сущность, статус и `VerificationCaseLimits.NameMaxLength` (100 символов). Реализации хранилища находятся в `VerificationHub.Persistence`. Проект `VerificationHub.Persistence.Migrations` сохраняет идентификаторы миграций и схему БД.
- В Linux прошли 68 тестов API и 4 теста PostgreSQL. Проверена подмена сервиса на всех трёх маршрутах через DI.
- Добавлены прямые тесты `VerificationCaseValidatorTests` для обязательных полей, длины имён и границ даты.
- По дополнительному замечанию ревью `IVerificationCaseValidator` зарегистрирован в DI. Добавлен тест подмены валидатора.
- В ветке `codex/kyc-case-api` подготовлены создание и получение заявки KYC, PostgreSQL/EF Core, миграция, Compose и Swagger в Development.
- Dockerfile собирает API в многоэтапном образе. Compose запускает API и PostgreSQL, ожидает готовности базы и применяет миграции в локальном окружении. Для демо используется локальный файл `.env`, исключённый из Git.
- Проверены `docker compose config --quiet`, `docker compose up --build -d --wait`, Swagger, создание и чтение заявки после перезапуска API. В CI добавлена сборка образа.
- Общие требования, технические решения, тесткейсы, планы и правила релизов ведутся в [GitHub Wiki](https://github.com/xardascl/VerificationHub/wiki) для всех репозиториев проекта.
- [Демонстрация API KYC](https://github.com/xardascl/VerificationHub/wiki/KycDemo) вынесена в отдельную страницу Wiki и доступна с её главной страницы. При изменении сценариев запуска обновляй Wiki в той же задаче.
- Docker Engine доступен. Локальный интеграционный тест PostgreSQL прошёл, включая перезапуск API. Все 23 HTTP-теста прошли в Linux SDK-контейнере с хранилищем в памяти. Повторный запуск HTTP-тестов в Windows блокируется политикой управления приложениями (0x800711C7).
- Сборка прошла без предупреждений, конфигурация Compose проверена. PR #3 слит в main. Проверка test в CI прошла успешно.
- FE и DevOps в предыдущей итерации не участвовали. Для текущей фичи они подключены. Автоматический деплой на общий стенд пока отсутствует.

## Цель

Разработать учебное приложение для проверки физических лиц (KYC) и компаний (KYB). На этом примере Андрей осваивает разработку с ИИ-агентами — от постановки задачи и проверки кода одного агента до распределения работы между несколькими участниками.

## Согласованное направление

Стартовая архитектура — модульный монолит. На первом этапе сервер разворачивается как одно приложение. Границы модулей уточняем по бизнес-сценариям. Добавляем компоненты по мере появления задач, на которых можно проверить их пользу.

| Область | Целевой стек |
| --- | --- |
| Сервер | C#, .NET 10, ASP.NET Core |
| Хранение данных | PostgreSQL, EF Core |
| Клиент | React, TypeScript |
| Асинхронное взаимодействие и кэш | RabbitMQ, Redis |
| Тестирование | xUnit, Testcontainers |
| Локальное окружение | Docker Desktop, Docker Compose |
| Разработка | Visual Studio, VS Code, Git, GitHub, Codex |

## Что уже есть

- Этап подготовки завершён. PR #1 слит в main.
- Созданы VerificationHub.slnx, ASP.NET Core API на .NET 10 и проект xUnit. API предоставляет GET /health.
- Добавлены Directory.Build.props, .gitignore и GitHub Actions. Два HTTP-теста прошли в CI.
- Для main включена обязательная проверка test с требованием актуальности ветки.
- Локальные тесты ранее блокировались политикой управления приложениями Windows. CI подтвердил выполнение обоих тестов.
## Предлагаемый маршрут

Порядок ниже задаёт маршрут дальнейшей разработки. Подготовка завершена.

1. **Подготовка.** Инициализировать Git, добавить .gitignore, создать решение .NET 10, ASP.NET Core API и проект xUnit. Проверить сборку, запуск API и первый тест. Учебная цель — поставить задачу одному агенту и оценить изменения по diff.
2. **Первая заявка.** Описать создание и чтение VerificationCase. Согласовать контракт API и правила валидации. Подключить PostgreSQL через Compose и EF Core. Проверить миграцию и сохранение заявки интеграционным тестом с Testcontainers.
3. **Интерфейс.** Реализовать создание и просмотр заявки на React с TypeScript. Проверить успешную отправку и обработку ошибки валидации. Сравнить результаты работы Backend и Frontend по общему контракту.
4. **Процесс проверки.** Определить допустимые переходы статусов и смоделировать внешнюю проверку бенефициара. При подключении RabbitMQ проверить повторную доставку одного результата. Для Redis сначала определить, какие данные допускают устаревание и как измерить эффект кэширования.
5. **Командная работа.** Разделить независимые задачи между агентами, провести ревью и собрать результат. Перенести воспроизводимые проверки в CI после выбора процесса работы с GitHub.

## Следующий шаг

Провести ревью изменений по #15 в порядке «контракт → API → интерфейс». До слияния для общей демонстрации использовать ветку `codex/kyc-passport-wizard` в обоих репозиториях приложения.
