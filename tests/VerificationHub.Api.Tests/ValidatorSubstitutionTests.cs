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
using VerificationHub.Persistence;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Api.Tests;

public sealed class ValidatorSubstitutionTests
{
    [Fact]
    public async Task Create_UsesValidatorRegisteredInDependencyInjection()
    {
        await AssertValidatorUsedAsync(true);
    }

    [Fact]
    public async Task List_UsesValidatorRegisteredInDependencyInjection()
    {
        await AssertValidatorUsedAsync(false);
    }

    private static async Task AssertValidatorUsedAsync(bool create)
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
        using var response = create
            ? await client.PostAsJsonAsync("/verification-cases",
                new { firstName = "Anna", lastName = "Example", dateOfBirth = "1995-04-12" })
            : await client.PostAsJsonAsync("/verification-cases/search", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Rejected by test validator", await response.Content.ReadAsStringAsync());
        Assert.Equal(create ? 1 : 0, validator.CreateCalls);
        Assert.Equal(create ? 0 : 1, validator.SortCalls);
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

        public Dictionary<string, string[]> ValidateList(SearchQuery query)
        {
            SortCalls++;
            return new() { ["sortDirection"] = ["Rejected by test validator"] };
        }
    }
}
