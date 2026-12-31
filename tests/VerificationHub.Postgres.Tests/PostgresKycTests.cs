using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Testcontainers.PostgreSql;
using VerificationHub.Host;
using Microsoft.EntityFrameworkCore;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.BusinessLogic.Kyc;
using VerificationHub.Persistence;
using VerificationHub.Persistence.Migrations;

namespace VerificationHub.Postgres.Tests;

public sealed class PostgresKycTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("verification_test")
        .WithUsername("verification_test")
        .WithPassword("synthetic_test_password")
        .Build();

    public Task InitializeAsync() => _database.StartAsync();

    public Task DisposeAsync() => _database.DisposeAsync().AsTask();

    [Fact]
    public async Task Passport_ConcurrentReplayAndCheck_PersistAcrossContexts()
    {
        var options = new DbContextOptionsBuilder<VerificationDbContext>()
            .UseNpgsql(_database.GetConnectionString(), postgres =>
                postgres.MigrationsAssembly(typeof(MigrationsAssembly).Assembly.FullName)).Options;
        await using (var migration = new VerificationDbContext(options))
            await migration.Database.MigrateAsync();
        var submission = new PassportSubmission("Иван", "Соколов", "Петрович", new DateOnly(1995, 4, 12),
            "1234", "567890", new DateOnly(2020, 2, 10), "Отдел тестового района", "123-456",
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "synthetic-ocr.png")));
        var key = Guid.NewGuid();
        async Task<(PassportVerificationResult Result, bool Created)> CreateAsync()
        {
            await using var db = new VerificationDbContext(options);
            var service = new PassportVerificationService(new PostgresPassportStore(db), new FixtureRecognizer(), new VerificationCaseValidator(), new PostgresVerificationCaseRepository(db));
            return await service.CreateAsync(key, submission, CancellationToken.None);
        }
        var results = await Task.WhenAll(CreateAsync(), CreateAsync());
        Assert.Single(results, x => x.Created);
        Assert.Equal(results[0].Result.Id, results[1].Result.Id);
        var id = results[0].Result.Id;
        await using (var db = new VerificationDbContext(options))
        {
            var service = new PassportVerificationService(new PostgresPassportStore(db), new FixtureRecognizer(), new VerificationCaseValidator(), new PostgresVerificationCaseRepository(db));
            var result = await service.CheckAsync(id, CancellationToken.None);
            Assert.Equal("DocumentVerified", result!.Status);
            Assert.Empty(result.Issues);
        }
        await using (var db = new VerificationDbContext(options))
        {
            Assert.Equal(1, await db.VerificationCases.CountAsync());
            Assert.Equal(1, await db.PassportDocuments.CountAsync());
            var service = new PassportVerificationService(new PostgresPassportStore(db), new FixtureRecognizer(), new VerificationCaseValidator(), new PostgresVerificationCaseRepository(db));
            Assert.Equal("DocumentVerified", (await service.CheckAsync(id, CancellationToken.None))!.Status);
        }
    }

    private sealed class FixtureRecognizer : IImageTextRecognizer
    {
        public Task<string> RecognizeAsync(Stream image, CancellationToken cancellationToken) => Task.FromResult("""
            ФАМИЛИЯ СОКОЛОВ
            ИМЯ ИВАН
            ОТЧЕСТВО ПЕТРОВИЧ
            ДАТА РОЖДЕНИЯ 12.04.1995
            СЕРИЯ 1234
            НОМЕР 567890
            ДАТА ВЫДАЧИ 10.02.2020
            КЕМ ВЫДАН ОТДЕЛ ТЕСТОВОГО РАЙОНА
            КОД ПОДРАЗДЕЛЕНИЯ 123-456
            """);
    }

    private async Task<WebApplication> StartApplicationAsync(bool applyMigrations)
    {
        var app = Program.CreateApplication([
            "--environment=Development",
            $"--ConnectionStrings:VerificationHub={_database.GetConnectionString()}",
            $"--Database:ApplyMigrations={applyMigrations}"
        ]);
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        return app;
    }

    [Fact]
    public async Task CreatedCase_SurvivesApplicationRestart()
    {
        Guid id;
        await using (var app = await StartApplicationAsync(applyMigrations: true))
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            using var created = await client.PostAsJsonAsync("/verification-cases",
                new { firstName = "Anna", lastName = "Example", patronymic = "Testovna", dateOfBirth = "1995-04-12" });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var body = await created.Content.ReadFromJsonAsync<JsonElement>();
            id = body.GetProperty("id").GetGuid();
            Assert.NotEqual(Guid.Empty, id);
            await app.StopAsync();
        }

        await using (var app = await StartApplicationAsync(applyMigrations: false))
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            using var response = await client.GetAsync($"/verification-cases/{id}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(id, body.GetProperty("id").GetGuid());
            Assert.Equal("Anna", body.GetProperty("firstName").GetString());
            Assert.Equal("Example", body.GetProperty("lastName").GetString());
            Assert.Equal("Testovna", body.GetProperty("patronymic").GetString());
            Assert.Equal("1995-04-12", body.GetProperty("dateOfBirth").GetString());
            Assert.Equal("Draft", body.GetProperty("status").GetString());
            await app.StopAsync();
        }
    }
}
