using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Queries;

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
                "Words may be skipped. Status and search are combined with AND. " +
                "Sort by createdAt (default), asc or desc (default desc), then id descending. " +
                "Page defaults to 1; pageSize defaults to 10 and supports 10, 20, 50, 100.")
            .Produces<PagedResult<VerificationCaseResponse>>()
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
        CancellationToken cancellationToken,
        string? search, string? status, string? fieldName, string? sortDirection, int? page, int? pageSize)
    {
        var query = new Query(BindSort(fieldName, sortDirection), BindFilters(search, status),
            new QueryPaging(page ?? 1, pageSize ?? 10));
        var errors = validator.ValidateList(query);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);
        return Results.Ok(await service.ListAsync(query, cancellationToken));
    }

    private static IReadOnlyList<QuerySort> BindSort(string? fieldName, string? sortDirection)
    {
        if (fieldName is null && sortDirection is null) return [];
        var direction = sortDirection?.Trim().ToLowerInvariant() switch
        {
            null or "desc" => SortDirection.Desc,
            "asc" => SortDirection.Asc,
            _ => SortDirection.Invalid
        };
        return [new QuerySort(fieldName ?? "createdAt", direction)];
    }

    private static IReadOnlyList<QueryFilter> BindFilters(string? search, string? status)
    {
        var filters = new List<QueryFilter>();
        if (!string.IsNullOrWhiteSpace(search)) filters.Add(new QueryFilter("search", search.Trim()));
        if (status is not null) filters.Add(new QueryFilter("status", status));
        return filters;
    }
}
