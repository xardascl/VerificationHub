using VerificationHub.Common.Abstractions.SearchQuery;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VerificationHub.Api.Kyc;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.BusinessLogic.Kyc;

namespace VerificationHub.Api.Tests;

public sealed class ServiceSubstitutionTests
{
    [Fact]
    public async Task Endpoints_UseRegisteredService()
    {
        var service = new StubService();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton<IVerificationCaseService>(service);
        var validator = new RecordingValidator();
        builder.Services.AddSingleton<IVerificationCaseValidator>(validator);

        await using var app = builder.Build();
        VerificationCaseEndpoints.Map(app);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var created = await client.PostAsJsonAsync("/verification-cases",
            new { firstName = "Anna", lastName = "Example", dateOfBirth = "1995-04-12" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<CreatedVerificationCase>())!.Id;
        Assert.Equal(service.Item.Id, id);
        Assert.Equal("Anna", service.Request?.FirstName);

        using var detail = await client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        Assert.Equal(service.Item, await detail.Content.ReadFromJsonAsync<VerificationCaseResponse>());
        Assert.Equal(id, service.RequestedId);

        using var list = await client.PostAsJsonAsync("/verification-cases/search", new
        {
            sort = new[] { new { fieldName = "createdAt", sortDirection = "AsC" } },
            filter = new[] { new { fieldName = "search", value = "Ex" } }
        });
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var page = await list.Content.ReadFromJsonAsync<PagedResult<VerificationCaseResponse>>();
        Assert.Equal(service.Item, Assert.Single(page!.Items));

        using var defaults = await client.PostAsJsonAsync("/verification-cases/search", new { });
        Assert.Equal(HttpStatusCode.OK, defaults.StatusCode);
        Assert.Collection(service.ListRequests,
            request =>
            {
                Assert.Equal(new SearchQueryFilter("search", "Ex"), Assert.Single(request.Filter));
                Assert.Equal(new SearchQuerySort("createdAt", SearchQuerySortDirection.Asc), Assert.Single(request.Sort));
                Assert.Equal(new SearchQueryPaging(1, 10), request.Paging);
            },
            request =>
            {
                Assert.Empty(request.Filter);
                Assert.Empty(request.Sort);
                Assert.Equal(new SearchQueryPaging(1, 10), request.Paging);
            });
        Assert.Equal(validator.Queries.Count, service.ListRequests.Count);
        for (var i = 0; i < validator.Queries.Count; i++)
            Assert.Same(validator.Queries[i], service.ListRequests[i]);
        Assert.Equal(1, service.CreateCalls);
        Assert.Equal(1, service.GetCalls);
        await app.StopAsync();
    }

    private sealed class StubService : IVerificationCaseService
    {
        public VerificationCaseResponse Item { get; } = new(
            Guid.NewGuid(), "Stub", "Result", null, new DateOnly(1990, 1, 1), "Draft",
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        public CreateVerificationCaseRequest? Request { get; private set; }
        public Guid RequestedId { get; private set; }
        public List<SearchQuery> ListRequests { get; } = [];
        public int CreateCalls { get; private set; }
        public int GetCalls { get; private set; }

        public Task<Guid> CreateAsync(CreateVerificationCaseRequest request, CancellationToken cancellationToken)
        {
            CreateCalls++;
            Request = request;
            return Task.FromResult(Item.Id);
        }

        public Task<VerificationCaseResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
        {
            GetCalls++;
            RequestedId = id;
            return Task.FromResult<VerificationCaseResponse?>(Item);
        }

        public Task<PagedResult<VerificationCaseResponse>> ListAsync(
            SearchQuery request, CancellationToken cancellationToken)
        {
            ListRequests.Add(request);
            return Task.FromResult(new PagedResult<VerificationCaseResponse>([Item], 1, 1, 10));
        }
    }

    private sealed class RecordingValidator : IVerificationCaseValidator
    {
        private readonly VerificationCaseValidator inner = new();
        public List<SearchQuery> Queries { get; } = [];
        public Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request) => inner.Validate(request);

        public Dictionary<string, string[]> ValidateList(SearchQuery query)
        {
            var sorts = query.Sort.ToArray();
            var filters = query.Filter.ToArray();
            var errors = inner.ValidateList(query);
            Assert.Equal(sorts, query.Sort);
            Assert.Equal(filters, query.Filter);
            Queries.Add(query);
            return errors;
        }
    }
}
