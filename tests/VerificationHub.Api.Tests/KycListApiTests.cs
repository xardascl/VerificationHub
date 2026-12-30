using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using VerificationHub.Host;

namespace VerificationHub.Api.Tests;

public sealed class KycListApiTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _app = Program.CreateApplication(["--environment=Development", "--Storage:UseInMemory=true"]);
        _app.Urls.Add("http://127.0.0.1:0");
        await _app.StartAsync();
        _client = new HttpClient { BaseAddress = new Uri(_app.Urls.Single()) };
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    private async Task<Guid> CreateAsync(string firstName, string lastName, string? patronymic = null)
    {
        using var response = await _client.PostAsJsonAsync("/verification-cases",
            new { firstName, lastName, patronymic, dateOfBirth = "1995-04-12" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CreatedCase>();
        Assert.NotNull(body);
        return body.Id;
    }

    private async Task<CaseItem[]> ListAsync(string? search = null, string? sortDirection = null)
    {
        var parameters = new List<string>();
        if (search is not null) parameters.Add($"search={Uri.EscapeDataString(search)}");
        if (sortDirection is not null) parameters.Add($"sortDirection={Uri.EscapeDataString(sortDirection)}");
        var path = "/verification-cases" + (parameters.Count == 0 ? "" : "?" + string.Join("&", parameters));
        using var response = await _client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CasePage>())!.Items;
    }

    [Fact]
    public async Task EmptyStore_ReturnsEmptyArray()
    {
        Assert.Empty(await ListAsync());
    }

    [Fact]
    public async Task List_DefaultsAndOutOfRangePages_ReturnMetadata()
    {
        await CreateAsync("Anna", "Example");
        var defaults = await _client.GetFromJsonAsync<CasePage>("/verification-cases");
        Assert.NotNull(defaults);
        Assert.Equal(1, defaults.Page);
        Assert.Equal(10, defaults.PageSize);
        Assert.Equal(1, defaults.TotalCount);
        Assert.Single(defaults.Items);

        var beyond = await _client.GetFromJsonAsync<CasePage>("/verification-cases?page=2147483647&pageSize=100");
        Assert.NotNull(beyond);
        Assert.Equal(int.MaxValue, beyond.Page);
        Assert.Equal(100, beyond.PageSize);
        Assert.Equal(1, beyond.TotalCount);
        Assert.Empty(beyond.Items);
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("page=-1", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=11", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("fieldName=other", "fieldName")]
    [InlineData("sortDirection=invalid", "sortDirection")]
    public async Task InvalidQuery_ReturnsValidationProblem(string query, string field)
    {
        using var response = await _client.GetAsync("/verification-cases?" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Theory]
    [InlineData("page=2147483648")]
    [InlineData("page=abc")]
    [InlineData("pageSize=abc")]
    public async Task InvalidIntegerQuery_ReturnsBadRequest(string query)
    {
        using var response = await _client.GetAsync("/verification-cases?" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StatusAndName_AreCombinedBeforePagination()
    {
        await CreateAsync("Anna", "Example");
        await CreateAsync("Boris", "Sample");
        var result = await _client.GetFromJsonAsync<CasePage>(
            "/verification-cases?search=Ex%20Anna&status=Draft&pageSize=10");
        Assert.NotNull(result);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Anna", Assert.Single(result.Items).FirstName);

        using var invalid = await _client.GetAsync("/verification-cases?status=unknown");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var problem = await invalid.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("status", out _));
    }

    [Fact]
    public async Task Pages_FilterBeforePaging_AndCoverAllMatchesWithoutDuplicates()
    {
        var expected = new HashSet<Guid>();
        for (var i = 0; i < 200; i++)
            expected.Add(await CreateAsync("Anna", "Example"));
        for (var i = 0; i < 12; i++)
            await CreateAsync("Boris", "Sample");

        var actual = new List<CaseItem>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await _client.GetFromJsonAsync<CasePage>(
                $"/verification-cases?search=Ex%20Anna&fieldName=createdAt&sortDirection=asc&page={page}&pageSize=100");
            Assert.NotNull(result);
            Assert.Equal(200, result.TotalCount);
            Assert.Equal(page, result.Page);
            Assert.Equal(100, result.PageSize);
            Assert.Equal(page <= 2 ? 100 : 0, result.Items.Length);
            actual.AddRange(result.Items);
        }
        Assert.Equal(200, actual.Select(x => x.Id).Distinct().Count());
        Assert.True(expected.SetEquals(actual.Select(x => x.Id)));
        for (var i = 1; i < actual.Count; i++)
        {
            Assert.True(actual[i - 1].CreatedAt <= actual[i].CreatedAt);
            if (actual[i - 1].CreatedAt == actual[i].CreatedAt)
                Assert.True(actual[i - 1].Id.CompareTo(actual[i].Id) > 0);
        }
    }

    [Fact]
    public async Task List_ReturnsFullDataAndOrdersByCreatedAtDescending()
    {
        var first = await CreateAsync("Anna", "Example", "Testovna");
        var second = await CreateAsync("Boris", "Sample");
        var items = await ListAsync();
        Assert.Equal(2, items.Length);
        Assert.Contains(items, item => item.Id == first);
        Assert.Contains(items, item => item.Id == second);
        Assert.True(items[0].CreatedAt >= items[1].CreatedAt);
        if (items[0].CreatedAt == items[1].CreatedAt)
            Assert.True(items[0].Id.CompareTo(items[1].Id) > 0);
        var anna = Assert.Single(items, item => item.Id == first);
        Assert.Equal("Anna", anna.FirstName);
        Assert.Equal("Example", anna.LastName);
        Assert.Equal("Testovna", anna.Patronymic);
        Assert.Equal("1995-04-12", anna.DateOfBirth);
        Assert.Equal("Draft", anna.Status);
        Assert.Equal(TimeSpan.Zero, anna.CreatedAt.Offset);
        using var detail = await _client.GetAsync($"/verification-cases/{first}");
        detail.EnsureSuccessStatusCode();
        var result = await detail.Content.ReadFromJsonAsync<CaseItem>();
        Assert.Equal(anna, result);
    }

    [Theory]
    [InlineData("Ex", 3)]
    [InlineData("Dev", 1)]
    [InlineData("Ex Anna", 2)]
    [InlineData("Anna Ex", 0)]
    [InlineData("xam", 0)]
    [InlineData("Ex Tes", 2)]
    [InlineData("  eX  \t aN   Te  ", 1)]
    [InlineData("Anna Tes", 1)]
    [InlineData("testovna", 2)]
    [InlineData("Tes An", 0)]
    [InlineData("Ex Ex", 0)]
    [InlineData("Ex nna", 0)]
    [InlineData("Ex An Tes T", 0)]
    [InlineData(".*", 0)]
    [InlineData("%", 0)]
    [InlineData("_", 0)]
    public async Task Search_MatchesDistinctWordPrefixesInDisplayOrder(string search, int expected)
    {
        await CreateAsync("Devops", "Example", "Testovna");
        await CreateAsync("Anna", "Example");
        await CreateAsync("Anna", "Example", "Testovna");

        Assert.Equal(expected, (await ListAsync(search)).Length);
    }

    [Fact]
    public async Task Search_IncludesWordsInsideCompoundNamesAndTreatsPunctuationLiterally()
    {
        var id = await CreateAsync("Anna Maria", "Van Example+");
        await CreateAsync("Anna Maria", "Van Example");

        Assert.Equal(id, Assert.Single(await ListAsync("ExaMple+ Mar")).Id);
        Assert.Empty(await ListAsync("Van Mar An"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankSearch_ReturnsAllCases(string search)
    {
        await CreateAsync("Anna", "Example");
        await CreateAsync("Boris", "Sample");
        Assert.Equal(2, (await ListAsync(search)).Length);
    }

    [Fact]
    public async Task SearchWithoutMatches_ReturnsEmptyArray()
    {
        await CreateAsync("Anna", "Example");
        Assert.Empty(await ListAsync("missing"));
    }

    [Fact]
    public async Task AscendingSort_OrdersByCreationTimeAndCombinesWithSearch()
    {
        await CreateAsync("Anna", "Example");
        await CreateAsync("Boris", "Example");
        await CreateAsync("Clara", "Sample");
        var items = await ListAsync("example", "asc");
        Assert.Equal(2, items.Length);
        Assert.True(items[0].CreatedAt <= items[1].CreatedAt);
        if (items[0].CreatedAt == items[1].CreatedAt)
            Assert.True(items[0].Id.CompareTo(items[1].Id) > 0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("invalid")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("99")]
    public async Task InvalidSortDirection_ReturnsBadRequest(string value)
    {
        using var response = await _client.GetAsync($"/verification-cases?sortDirection={Uri.EscapeDataString(value)}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("sortDirection", out _));
    }

    private sealed record CasePage(CaseItem[] Items, long TotalCount, int Page, int PageSize);
    private sealed record CreatedCase(Guid Id);
    private sealed record CaseItem(Guid Id, string FirstName, string LastName, string? Patronymic,
        string DateOfBirth, string Status, DateTimeOffset CreatedAt);
}
