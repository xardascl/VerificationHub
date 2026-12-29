using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Testcontainers.PostgreSql;
using VerificationHub.Host;
using VerificationHub.Persistence;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Persistence.Migrations;

namespace VerificationHub.Postgres.Tests;

public sealed class KycListPostgresTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("verification_test")
        .WithUsername("verification_test")
        .WithPassword("synthetic_test_password")
        .Build();

    public Task InitializeAsync() => database.StartAsync();
    public Task DisposeAsync() => database.DisposeAsync().AsTask();

    [Fact]
    public async Task Migration_LegacyCase_HasUnknownCreationTime()
    {
        var options = new DbContextOptionsBuilder<VerificationDbContext>()
            .UseNpgsql(database.GetConnectionString(), postgres =>
                postgres.MigrationsAssembly(typeof(MigrationsAssembly).Assembly.FullName))
            .Options;
        await using var db = new VerificationDbContext(options);
        await db.GetService<IMigrator>().MigrateAsync("20261224161206_InitialVerificationCases");

        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO "VerificationCases" ("Id", "FirstName", "LastName", "DateOfBirth", "Status") VALUES ({id}, 'Anna', 'Example', '1995-04-12', 'Draft')""");
        await db.Database.MigrateAsync();

        Assert.False(db.Database.HasPendingModelChanges());
        var legacy = await db.VerificationCases.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal(DateTime.UnixEpoch, legacy.CreatedAt);
    }

    [Fact]
    public async Task Search_FiltersByOrderedLiteralPrefixesInPostgres()
    {
        var options = new DbContextOptionsBuilder<VerificationDbContext>()
            .UseNpgsql(database.GetConnectionString(), postgres =>
                postgres.MigrationsAssembly(typeof(MigrationsAssembly).Assembly.FullName))
            .Options;
        await using var db = new VerificationDbContext(options);
        await db.Database.MigrateAsync();
        var repository = new PostgresVerificationCaseRepository(db);
        var birthDate = new DateOnly(1995, 4, 12);
        var devops = new VerificationCase("Devops", "Example", "Testovna", birthDate);
        var anna = new VerificationCase("Anna", "Example", null, birthDate);
        var annaWithPatronymic = new VerificationCase("Anna", "Example", "Testovna", birthDate);
        var compound = new VerificationCase("Анна Мария", "Ван Пример+", null, birthDate);
        db.AddRange(devops, anna, annaWithPatronymic, compound);
        await db.SaveChangesAsync();

        async Task AssertMatches(string search, params VerificationCase[] expected)
        {
            var matches = await repository.ListAsync(new VerificationCaseQuery(search, false), CancellationToken.None);
            Assert.Equal(expected.Select(x => x.Id).Order(), matches.Select(x => x.Id).Order());
        }

        await AssertMatches("Ex", devops, anna, annaWithPatronymic);
        await AssertMatches("Dev", devops);
        await AssertMatches("Ex Anna", anna, annaWithPatronymic);
        await AssertMatches("Anna Ex");
        await AssertMatches("xam");
        await AssertMatches("Ex Tes", devops, annaWithPatronymic);
        await AssertMatches("  eX  \t aN   Te  ", annaWithPatronymic);
        await AssertMatches("Ex Ex");
        await AssertMatches("ПрИмер+ МаР", compound);
        await AssertMatches("МаР ПрИмер+");
        await AssertMatches(".*");
        await AssertMatches("%");
        await AssertMatches("_");
        await AssertMatches("Ex\0");
        await AssertMatches(string.Join(" ", Enumerable.Repeat("a", 1000)));
    }

    [Fact]
    public async Task List_FiltersCyrillicNamesAndSortsByCreationTime()
    {
        await using var app = Program.CreateApplication([
            "--environment=Development",
            $"--ConnectionStrings:VerificationHub={database.GetConnectionString()}",
            "--Database:ApplyMigrations=true"
        ]);
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        foreach (var name in new[] { "Анна", "Борис", "Анна" })
        {
            using var response = await client.PostAsJsonAsync("/verification-cases",
                new { firstName = name, lastName = "Примеров", dateOfBirth = "1995-04-12" });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var term = Uri.EscapeDataString("  аНнА  ");
        var ascending = await client.GetFromJsonAsync<JsonElement[]>(
            $"/verification-cases?search={term}&sortDirection=asc");
        var descending = await client.GetFromJsonAsync<JsonElement[]>(
            $"/verification-cases?search={term}&sortDirection=desc");
        Assert.NotNull(ascending);
        Assert.NotNull(descending);
        Assert.Equal(2, ascending.Length);
        Assert.Equal(2, descending.Length);
        Assert.Equal(ascending[0].GetProperty("id").GetGuid(), descending[1].GetProperty("id").GetGuid());
        Assert.Equal(ascending[1].GetProperty("id").GetGuid(), descending[0].GetProperty("id").GetGuid());
        Assert.EndsWith("Z", ascending[0].GetProperty("createdAt").GetString());
        Assert.True(ascending[0].GetProperty("createdAt").GetDateTime() <=
            ascending[1].GetProperty("createdAt").GetDateTime());
        await app.StopAsync();
    }
}
