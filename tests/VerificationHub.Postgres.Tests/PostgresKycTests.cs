using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Testcontainers.PostgreSql;
using VerificationHub.Host;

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
