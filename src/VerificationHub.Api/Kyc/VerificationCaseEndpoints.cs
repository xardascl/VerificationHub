namespace VerificationHub.Api.Kyc;

public sealed record CreateVerificationCaseRequest(
    string? FirstName, string? LastName, string? Patronymic, DateOnly? DateOfBirth);

public sealed record CreatedVerificationCase(Guid Id);

public sealed record VerificationCaseResponse(
    Guid Id, string FirstName, string LastName, string? Patronymic, DateOnly DateOfBirth,
    string Status);

public static class VerificationCaseEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/verification-cases").WithTags("Verification cases");
        group.MapPost("/", CreateAsync)
            .WithName("CreateVerificationCase")
            .Produces<CreatedVerificationCase>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
        group.MapGet("/{id:guid}", GetAsync)
            .WithName("GetVerificationCase")
            .Produces<VerificationCaseResponse>()
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CreateAsync(
        CreateVerificationCaseRequest request, IVerificationCaseRepository repository,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateName(request.FirstName, "firstName", true, errors);
        ValidateName(request.LastName, "lastName", true, errors);
        ValidateName(request.Patronymic, "patronymic", false, errors);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.DateOfBirth is null || request.DateOfBirth == default(DateOnly) ||
            request.DateOfBirth > today)
            errors["dateOfBirth"] = ["A valid date of birth not in the future is required."];

        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var entity = new VerificationCase(request.FirstName!.Trim(), request.LastName!.Trim(),
            string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim(),
            request.DateOfBirth!.Value);
        await repository.CreateAsync(entity, cancellationToken);
        return Results.CreatedAtRoute(routeName: "GetVerificationCase",
            routeValues: new { id = entity.Id }, value: new CreatedVerificationCase(entity.Id));
    }

    private static async Task<IResult> GetAsync(
        Guid id, IVerificationCaseRepository repository, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAsync(id, cancellationToken);
        return entity is null
            ? Results.NotFound()
            : Results.Ok(new VerificationCaseResponse(entity.Id, entity.FirstName, entity.LastName,
                entity.Patronymic, entity.DateOfBirth, entity.Status.ToString()));
    }

    private static void ValidateName(string? value, string key, bool required,
        Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            if (required) errors[key] = ["A non-empty name is required."];
        }
        else if (value.Trim().Length > 100)
        {
            errors[key] = ["The name must be at most 100 characters."];
        }
    }
}
