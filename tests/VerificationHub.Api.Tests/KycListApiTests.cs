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

    private async Task<CasePage> SearchAsync(object query)
    {
        using var response = await _client.PostAsJsonAsync("/verification-cases/search", query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CasePage>())!;
    }

    private async Task<CaseItem[]> ListAsync(string? search = null, string? sortDirection = null)
    {
        var sort = sortDirection is null ? Array.Empty<object>() : [new { fieldName = "createdAt", sortDirection }];
        var filter = search is null ? Array.Empty<object>() : [new { fieldName = "search", value = search }];
        return (await SearchAsync(new { sort, filter, paging = new { page = 1, pageSize = 100 } })).Items;
    }

    [Fact]
    public async Task List_DefaultsAndOutOfRangePages_ReturnMetadata()
    {
        await CreateAsync("Anna", "Example");
        var defaults = await SearchAsync(new { });
        Assert.Equal(1, defaults.Page);
        Assert.Equal(10, defaults.PageSize);
        Assert.Equal(1, defaults.TotalCount);
        Assert.Single(defaults.Items);
        var partial = await SearchAsync(new { paging = new { pageSize = 20 } });
        Assert.Equal(1, partial.Page);
        Assert.Equal(20, partial.PageSize);
        var beyond = await SearchAsync(new { paging = new { page = int.MaxValue, pageSize = 100 } });
        Assert.Equal(int.MaxValue, beyond.Page);
        Assert.Equal(100, beyond.PageSize);
        Assert.Equal(1, beyond.TotalCount);
        Assert.Empty(beyond.Items);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{"sort":null}""")]
    [InlineData("""{"filter":null}""")]
    [InlineData("""{"paging":null}""")]
    [InlineData("""{"unknown":1}""")]
    [InlineData("""{"paging":{"extra":1}}""")]
    [InlineData("""{"sort":[null]}""")]
    [InlineData("""{"filter":[null]}""")]
    [InlineData("""{"sort":[{"fieldName":"createdAt","sortDirection":null}]}""")]
    [InlineData("""{"sort":[{"fieldName":null,"sortDirection":"asc"}]}""")]
    [InlineData("""{"filter":[{"fieldName":"search","value":"A","extra":1}]}""")]
    [InlineData("""{"paging":{"page":null}}""")]
    [InlineData("""{"paging":{"pageSize":null}}""")]
    [InlineData("""{"sort":[{"fieldName":"createdAt","sortDirection":"sideways"}]}""")]
    [InlineData("""{"sort":[{"fieldName":"createdAt","sortDirection":"asc, desc"}]}""")]
    [InlineData("""{"sort":[{"fieldName":"createdAt","sortDirection":1}]}""")]
    [InlineData("""{"sort":[{"fieldName":"createdAt","sortDirection":"1"}]}""")]
    [InlineData("""{"sort":[{"fieldName":"createdAt"}]}""")]
    [InlineData("""{"sort":[{"sortDirection":"asc"}]}""")]
    [InlineData("""{"filter":[{"fieldName":"search"}]}""")]
    [InlineData("""{"filter":[{"value":"Anna"}]}""")]
    [InlineData("""{"filter":[{"fieldName":"search","value":null}]}""")]
    [InlineData("""{"filter":[{"fieldName":"search","value":42}]}""")]
    [InlineData("""{"filter":[{"fieldName":"search","value":"A"},{"fieldName":"search","value":"B"}]}""")]
    [InlineData("""{"sort":[{"fieldName":"createdAt","sortDirection":"asc"},{"fieldName":"createdAt","sortDirection":"desc"}]}""")]
    [InlineData("""{"filter":[{"fieldName":"unknown","value":"A"}]}""")]
    [InlineData("""{"filter":[{"fieldName":"status","value":"unknown"}]}""")]
    [InlineData("""{"sort":[{"fieldName":"unknown","sortDirection":"asc"}]}""")]
    [InlineData("""{"paging":{"page":0}}""")]
    [InlineData("""{"paging":{"page":2147483648}}""")]
    [InlineData("""{"paging":{"page":"1"}}""")]
    [InlineData("""{"paging":{"pageSize":11}}""")]
    public async Task InvalidSearch_ReturnsBadRequest(string json)
    {
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync("/verification-cases/search", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SearchWithoutBody_ReturnsBadRequest()
    {
        using var response = await _client.PostAsync("/verification-cases/search",
            new StringContent("", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SearchResponse_ContainsContractFields()
    {
        var id = await CreateAsync("Anna", "Example", "Testovna");
        using var response = await _client.PostAsJsonAsync("/verification-cases/search", new
        {
            sort = new[] { new { fieldName = "createdAt", sortDirection = "desc" } },
            filter = new[] { new { fieldName = "search", value = "Ex Anna" } },
            paging = new { page = 1, pageSize = 10 }
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(10, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, body.GetProperty("totalCount").GetInt64());
        var item = Assert.Single(body.GetProperty("items").EnumerateArray());
        Assert.Equal(id, item.GetProperty("id").GetGuid());
        Assert.Equal("Anna", item.GetProperty("firstName").GetString());
        Assert.Equal("Example", item.GetProperty("lastName").GetString());
        Assert.Equal("Testovna", item.GetProperty("patronymic").GetString());
        Assert.Equal("1995-04-12", item.GetProperty("dateOfBirth").GetString());
        Assert.Equal("Draft", item.GetProperty("status").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.String, item.GetProperty("createdAt").ValueKind);
    }

    [Fact]
    public async Task StatusAndName_AreCombinedBeforePagination()
    {
        await CreateAsync("Anna", "Example");
        await CreateAsync("Boris", "Sample");
        var result = await SearchAsync(new { filter = new[] {
            new { fieldName = "search", value = "Ex Anna" }, new { fieldName = "status", value = "Draft" }
        }, paging = new { pageSize = 10 } });
        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Anna", Assert.Single(result.Items).FirstName);
    }

    [Fact]
    public async Task Pages_FilterBeforePaging_AndCoverAllMatchesWithoutDuplicates()
    {
        var expected = new HashSet<Guid>();
        for (var i = 0; i < 200; i++) expected.Add(await CreateAsync("Anna", "Example"));
        for (var i = 0; i < 12; i++) await CreateAsync("Boris", "Sample");
        var actual = new List<CaseItem>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await SearchAsync(new {
                sort = new[] { new { fieldName = "createdAt", sortDirection = "asc" } },
                filter = new[] { new { fieldName = "search", value = "Ex Anna" } },
                paging = new { page, pageSize = 100 }
            });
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

    private sealed record CasePage(CaseItem[] Items, long TotalCount, int Page, int PageSize);
    private sealed record CreatedCase(Guid Id);
    private sealed record CaseItem(Guid Id, string FirstName, string LastName, string? Patronymic,
        string DateOfBirth, string Status, DateTimeOffset CreatedAt);
}
