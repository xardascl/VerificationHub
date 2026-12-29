using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VerificationHub.Api.Kyc;
using VerificationHub.Kyc;
using VerificationHub.Persistence;

namespace VerificationHub.Api.Tests;

public sealed class ValidatorSubstitutionTests
{
    [Fact]
    public async Task Create_UsesValidatorRegisteredInDependencyInjection()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddScoped<VerificationCaseService>();
        builder.Services.AddSingleton<IVerificationCaseRepository, InMemoryVerificationCaseRepository>();
        builder.Services.AddSingleton<IVerificationCaseValidator, RejectingValidator>();

        await using var app = builder.Build();
        VerificationCaseEndpoints.Map(app);
        await app.StartAsync();

        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var response = await client.PostAsJsonAsync("/verification-cases",
            new { firstName = "Anna", lastName = "Example", dateOfBirth = "1995-04-12" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Rejected by test validator", await response.Content.ReadAsStringAsync());
        await app.StopAsync();
    }

    private sealed class RejectingValidator : IVerificationCaseValidator
    {
        public Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request) =>
            new() { ["firstName"] = ["Rejected by test validator"] };
    }
}
