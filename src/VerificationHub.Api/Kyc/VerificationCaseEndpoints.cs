using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;

namespace VerificationHub.Api.Kyc;

public static class VerificationCaseEndpoints
{
    private const string GetRouteName = "GetVerificationCase";

    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/verification-cases").WithTags("Verification cases");
        group.MapPost("/", CreateAsync)
            .Produces<CreatedVerificationCase>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
        group.MapGet("/{id:guid}", GetAsync)
            .WithName(GetRouteName)
            .Produces<VerificationCaseResponse>()
            .Produces(StatusCodes.Status404NotFound);
        group.MapGet("/", ListAsync)
            .WithDescription("Searches literal word prefixes in last, first, patronymic order, ignoring case. " +
                "Words may be skipped. Whitespace separates words and each word may match once. " +
                "Sort by creation time with sortDirection=asc or desc (default desc), then by id descending.")
            .Produces<VerificationCaseResponse[]>()
            .ProducesValidationProblem();
    }

    private static async Task<IResult> CreateAsync(
        CreateVerificationCaseRequest request, IVerificationCaseService service,
        IVerificationCaseValidator validator,
        CancellationToken cancellationToken)
    {
        var errors = validator.Validate(request);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var id = await service.CreateAsync(request, cancellationToken);
        return Results.CreatedAtRoute(routeName: GetRouteName,
            routeValues: new { id }, value: new CreatedVerificationCase(id));
    }

    private static async Task<IResult> GetAsync(
        Guid id, IVerificationCaseService service, CancellationToken cancellationToken)
    {
        var response = await service.GetAsync(id, cancellationToken);
        return response is null ? Results.NotFound() : Results.Ok(response);
    }

    private static async Task<IResult> ListAsync(
        IVerificationCaseService service, IVerificationCaseValidator validator,
        CancellationToken cancellationToken, string? search, string? sortDirection)
    {
        var errors = validator.ValidateSortDirection(sortDirection, out var ascending);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);
        return Results.Ok(await service.ListAsync(new ListVerificationCasesRequest(search, ascending), cancellationToken));
    }
}
