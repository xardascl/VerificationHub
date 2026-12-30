using VerificationHub.Common.Abstractions.SearchQuery;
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
            var matches = await repository.ListAsync(new SearchQuery(
                [new SearchQuerySort("createdAt", SearchQuerySortDirection.Desc)], [new SearchQueryFilter("search", search)],
                new SearchQueryPaging(1, 100)), CancellationToken.None);
            Assert.Equal(expected.Select(x => x.Id).Order(), matches.Items.Select(x => x.Id).Order());
            Assert.Equal(expected.Length, matches.TotalCount);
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
    public async Task List_CombinesFiltersBeforePaging_AndBreaksDateTiesById()
    {
        var options = new DbContextOptionsBuilder<VerificationDbContext>()
            .UseNpgsql(database.GetConnectionString(), postgres =>
                postgres.MigrationsAssembly(typeof(MigrationsAssembly).Assembly.FullName))
            .Options;
        await using var db = new VerificationDbContext(options);
        await db.Database.MigrateAsync();
        var cases = Enumerable.Range(0, 25)
            .Select(i => new VerificationCase("Anna", i < 20 ? "Example" : "Sample", null, new DateOnly(1995, 4, 12)))
            .ToArray();
        db.AddRange(cases);
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync("""UPDATE "VerificationCases" SET "CreatedAt" = '2020-01-01T00:00:00Z'""");
        var repository = new PostgresVerificationCaseRepository(db);
        var filters = new SearchQueryFilter[] { new("search", "Ex Anna"), new("status", "Draft") };
        var expected = cases.Take(20).Select(x => x.Id).OrderDescending().ToArray();
        foreach (var sort in new SearchQuerySort?[] { null, new("createdAt", SearchQuerySortDirection.Asc), new("createdAt", SearchQuerySortDirection.Desc) })
        {
            var actual = new List<Guid>();
            for (var page = 1; page <= 3; page++)
            {
                var result = await repository.ListAsync(new SearchQuery(sort is null ? [] : [sort], filters, new SearchQueryPaging(page, 10)), CancellationToken.None);
                Assert.Equal(20, result.TotalCount);
                Assert.Equal(page, result.Page);
                Assert.Equal(10, result.PageSize);
                actual.AddRange(result.Items.Select(x => x.Id));
            }
            Assert.Equal(expected, actual);
        }
        var none = await repository.ListAsync(new SearchQuery([],
            [new("search", "Ex Anna"), new("status", "Rejected")], new SearchQueryPaging(1, 10)), CancellationToken.None);
        Assert.Equal(0, none.TotalCount);
        Assert.Empty(none.Items);
        var beyond = await repository.ListAsync(new SearchQuery([], filters,
            new SearchQueryPaging(int.MaxValue, 100)), CancellationToken.None);
        Assert.Equal(20, beyond.TotalCount);
        Assert.Empty(beyond.Items);

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE "VerificationCases" SET "CreatedAt" = '2030-01-01T00:00:00Z' WHERE "Id" = {expected[^1]}""");
        var noSort = await repository.ListAsync(new SearchQuery([], filters,
            new SearchQueryPaging(1, 100)), CancellationToken.None);
        Assert.Equal(expected, noSort.Items.Select(x => x.Id));
    }

    [Fact]
    public async Task SearchQueryPipeline_MultipleSortKeys_TranslatesToPostgres()
    {
        var options = new DbContextOptionsBuilder<VerificationDbContext>()
            .UseNpgsql(database.GetConnectionString(), postgres =>
                postgres.MigrationsAssembly(typeof(MigrationsAssembly).Assembly.FullName))
            .Options;
        await using var db = new VerificationDbContext(options);
        await db.Database.MigrateAsync();
        var alpha = new VerificationCase("Anna", "Alpha", null, new DateOnly(1995, 4, 12));
        var beta = new VerificationCase("Boris", "Beta", null, new DateOnly(1995, 4, 12));
        var gamma = new VerificationCase("Clara", "Gamma", null, new DateOnly(1995, 4, 12));
        var alphaTie = new VerificationCase("Dora", "Alpha", null, new DateOnly(1995, 4, 12));
        db.AddRange(alpha, beta, gamma, alphaTie);
        await db.SaveChangesAsync();
        var older = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var newer = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE "VerificationCases" SET "CreatedAt" = {older} WHERE "Id" IN ({alpha.Id}, {beta.Id}, {alphaTie.Id})""");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE "VerificationCases" SET "CreatedAt" = {newer} WHERE "Id" = {gamma.Id}""");
        var query = new SearchQuery([new("createdAt", SearchQuerySortDirection.Desc), new("lastName", SearchQuerySortDirection.Asc)],
            [], new SearchQueryPaging(1, 10));
        var keys = new Dictionary<string, ISearchQuerySortKey<VerificationCase>>
        {
            ["createdAt"] = new SearchQuerySortKey<VerificationCase, DateTime>(x => x.CreatedAt),
            ["lastName"] = new SearchQuerySortKey<VerificationCase, string>(x => x.LastName)
        };
        var ordered = SearchQueryPipeline.ApplySort(db.VerificationCases.AsNoTracking(), query, keys, x => x.Id);
        var ids = await ordered.Select(x => x.Id).ToArrayAsync();
        var alphaIds = new[] { alpha.Id, alphaTie.Id }.OrderDescending();
        Assert.Equal(new[] { gamma.Id }.Concat(alphaIds).Append(beta.Id), ids);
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

        async Task<PagedResult<JsonElement>?> SearchAsync(string direction)
        {
            using var response = await client.PostAsJsonAsync("/verification-cases/search", new
            {
                sort = new[] { new { fieldName = "createdAt", sortDirection = direction } },
                filter = new[] { new { fieldName = "search", value = "  аНнА  " } }
            });
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<PagedResult<JsonElement>>();
        }
        var ascendingPage = await SearchAsync("asc");
        var descendingPage = await SearchAsync("desc");
        Assert.NotNull(ascendingPage);
        Assert.NotNull(descendingPage);
        Assert.Equal(2, ascendingPage.TotalCount);
        Assert.Equal(2, descendingPage.TotalCount);
        var ascending = ascendingPage.Items;
        var descending = descendingPage.Items;
        Assert.Equal(2, ascending.Count);
        Assert.Equal(2, descending.Count);
        Assert.Equal(ascending[0].GetProperty("id").GetGuid(), descending[1].GetProperty("id").GetGuid());
        Assert.Equal(ascending[1].GetProperty("id").GetGuid(), descending[0].GetProperty("id").GetGuid());
        Assert.EndsWith("Z", ascending[0].GetProperty("createdAt").GetString());
        Assert.True(ascending[0].GetProperty("createdAt").GetDateTime() <=
            ascending[1].GetProperty("createdAt").GetDateTime());
        await app.StopAsync();
    }
}
