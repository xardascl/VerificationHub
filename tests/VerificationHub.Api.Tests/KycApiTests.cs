using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using VerificationHub.Host;

namespace VerificationHub.Api.Tests;

public sealed class KycApiTests : IAsyncLifetime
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

    [Fact]
    public async Task CreateAndGet_ReturnsDataAndDraftStatus()
    {
        var request = new { firstName = "Anna", lastName = "Example", patronymic = "Testovna", dateOfBirth = "1995-04-12" };
        using var created = await _client.PostAsJsonAsync("/verification-cases", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.NotNull(created.Headers.Location);

        using var response = await _client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, result.GetProperty("id").GetGuid());
        Assert.Equal("Anna", result.GetProperty("firstName").GetString());
        Assert.Equal("Example", result.GetProperty("lastName").GetString());
        Assert.Equal("Testovna", result.GetProperty("patronymic").GetString());
        Assert.Equal("1995-04-12", result.GetProperty("dateOfBirth").GetString());
        Assert.Equal("Draft", result.GetProperty("status").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task OptionalPatronymic_IsAccepted(string? patronymic)
    {
        using var created = await _client.PostAsJsonAsync("/verification-cases",
            new { firstName = "Anna", lastName = "Example", patronymic, dateOfBirth = "1995-04-12" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var response = await _client.GetAsync(created.Headers.Location);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, result.GetProperty("patronymic").ValueKind);
    }

    [Theory]
    [InlineData("", "Example", "1995-04-12")]
    [InlineData("  ", "Example", "1995-04-12")]
    [InlineData("Anna", "", "1995-04-12")]
    [InlineData("Anna", "  ", "1995-04-12")]
    [InlineData(null, "Example", "1995-04-12")]
    [InlineData("Anna", null, "1995-04-12")]
    [InlineData("Anna", "Example", "9999-12-31")]
    [InlineData("Anna", "Example", "not-a-date")]
    [InlineData("Anna", "Example", null)]
    public async Task InvalidInput_ReturnsBadRequest(string? firstName, string? lastName, string? dateOfBirth)
    {
        using var response = await _client.PostAsJsonAsync("/verification-cases", new { firstName, lastName, dateOfBirth });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MissingDateAndMalformedJson_ReturnBadRequest()
    {
        using var missing = await _client.PostAsJsonAsync("/verification-cases", new { firstName = "Anna", lastName = "Example" });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        using var content = new StringContent("{", Encoding.UTF8, "application/json");
        using var malformed = await _client.PostAsync("/verification-cases", content);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        using var response = await _client.GetAsync($"/verification-cases/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task InvalidId_ReturnsNotFound()
    {
        using var response = await _client.GetAsync("/verification-cases/not-a-guid");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TodayAndMaximumLength_AreAcceptedAndNamesAreTrimmed()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        var name = new string('A', 100);
        using var created = await _client.PostAsJsonAsync("/verification-cases",
            new { firstName = $"  {name}  ", lastName = " Example ", patronymic = "  ", dateOfBirth = today });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var response = await _client.GetAsync(created.Headers.Location);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(name, body.GetProperty("firstName").GetString());
        Assert.Equal("Example", body.GetProperty("lastName").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("patronymic").ValueKind);
        Assert.Equal(today, body.GetProperty("dateOfBirth").GetString());
    }

    [Theory]
    [InlineData("firstName")]
    [InlineData("lastName")]
    [InlineData("patronymic")]
    public async Task NameExceedingLimit_ReturnsBadRequest(string field)
    {
        var request = new Dictionary<string, object?>
        {
            ["firstName"] = "Anna",
            ["lastName"] = "Example",
            ["dateOfBirth"] = "1995-04-12",
            [field] = new string('A', 101)
        };
        using var response = await _client.PostAsJsonAsync("/verification-cases", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EmptyJsonBody_ReturnsBadRequest()
    {
        using var content = new StringContent("", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync("/verification-cases", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task IdenticalRequests_CreateIndependentCases()
    {
        var request = new { firstName = "Anna", lastName = "Example", dateOfBirth = "1995-04-12" };
        using var first = await _client.PostAsJsonAsync("/verification-cases", request);
        using var second = await _client.PostAsJsonAsync("/verification-cases", request);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.NotEqual(first.Headers.Location, second.Headers.Location);
        using var firstRead = await _client.GetAsync(first.Headers.Location);
        using var secondRead = await _client.GetAsync(second.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, firstRead.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondRead.StatusCode);
    }
}
