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
using VerificationHub.Persistence;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Api.Tests;

public sealed class ValidatorSubstitutionTests
{
    [Fact]
    public async Task Create_UsesValidatorRegisteredInDependencyInjection()
    {
        await AssertValidatorUsedAsync(HttpMethod.Post);
    }

    [Fact]
    public async Task List_UsesValidatorRegisteredInDependencyInjection()
    {
        await AssertValidatorUsedAsync(HttpMethod.Get);
    }

    private static async Task AssertValidatorUsedAsync(HttpMethod method)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddScoped<IVerificationCaseService, VerificationCaseService>();
        builder.Services.AddSingleton<IVerificationCaseRepository, InMemoryVerificationCaseRepository>();
        var validator = new RejectingValidator();
        builder.Services.AddSingleton<IVerificationCaseValidator>(validator);

        await using var app = builder.Build();
        VerificationCaseEndpoints.Map(app);
        await app.StartAsync();

        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var response = method == HttpMethod.Post
            ? await client.PostAsJsonAsync("/verification-cases",
                new { firstName = "Anna", lastName = "Example", dateOfBirth = "1995-04-12" })
            : await client.GetAsync("/verification-cases?sortDirection=asc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Rejected by test validator", await response.Content.ReadAsStringAsync());
        Assert.Equal(method == HttpMethod.Post ? 1 : 0, validator.CreateCalls);
        Assert.Equal(method == HttpMethod.Get ? 1 : 0, validator.SortCalls);
        await app.StopAsync();
    }

    private sealed class RejectingValidator : IVerificationCaseValidator
    {
        public int CreateCalls { get; private set; }
        public int SortCalls { get; private set; }

        public Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request)
        {
            CreateCalls++;
            return new() { ["firstName"] = ["Rejected by test validator"] };
        }

        public Dictionary<string, string[]> ValidateList(ListVerificationCasesParameters parameters,
            out ListVerificationCasesRequest request)
        {
            SortCalls++;
            request = new ListVerificationCasesRequest(null, [], new QueryPaging(1, 10));
            return new() { ["sortDirection"] = ["Rejected by test validator"] };
        }
    }
}
