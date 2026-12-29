using VerificationHub.Queries;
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
        builder.Services.AddSingleton<IVerificationCaseValidator, VerificationCaseValidator>();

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

        using var list = await client.GetAsync("/verification-cases?search=Ex&sortDirection=asc");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var page = await list.Content.ReadFromJsonAsync<PagedResult<VerificationCaseResponse>>();
        Assert.Equal(service.Item, Assert.Single(page!.Items));

        using var defaults = await client.GetAsync("/verification-cases");
        Assert.Equal(HttpStatusCode.OK, defaults.StatusCode);
        Assert.Collection(service.ListRequests,
            request =>
            {
                Assert.Equal(new QueryFilter("search", "Ex"), Assert.Single(request.Filters));
                Assert.Equal(new QuerySort("createdAt", SortDirection.Asc), request.Sort);
                Assert.Equal(new QueryPaging(1, 10), request.Paging);
            },
            request =>
            {
                Assert.Empty(request.Filters);
                Assert.Equal(new QuerySort("createdAt", SortDirection.Desc), request.Sort);
                Assert.Equal(new QueryPaging(1, 10), request.Paging);
            });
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
        public List<ListVerificationCasesRequest> ListRequests { get; } = [];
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
            ListVerificationCasesRequest request, CancellationToken cancellationToken)
        {
            ListRequests.Add(request);
            return Task.FromResult(new PagedResult<VerificationCaseResponse>([Item], 1, 1, 10));
        }
    }
}
