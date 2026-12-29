using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.BusinessLogic.Kyc;

public sealed class VerificationCaseValidator : IVerificationCaseValidator
{
    public Dictionary<string, string[]> ValidateSortDirection(string? sortDirection, out bool ascending)
    {
        var direction = sortDirection?.Trim().ToLowerInvariant() ?? "desc";
        ascending = direction == "asc";
        if (direction is not ("asc" or "desc"))
            return new Dictionary<string, string[]> { ["sortDirection"] = ["Use asc or desc."] };
        return new Dictionary<string, string[]>();
    }

    public Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateName(request.FirstName, "firstName", true, errors);
        ValidateName(request.LastName, "lastName", true, errors);
        ValidateName(request.Patronymic, "patronymic", false, errors);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.DateOfBirth is null || request.DateOfBirth == default(DateOnly) ||
            request.DateOfBirth > today)
            errors["dateOfBirth"] = ["A valid date of birth not in the future is required."];

        return errors;
    }

    private static void ValidateName(string? value, string key, bool required,
        Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            if (required) errors[key] = ["A non-empty name is required."];
        }
        else if (value.Trim().Length > VerificationCaseLimits.NameMaxLength)
        {
            errors[key] = [$"The name must be at most {VerificationCaseLimits.NameMaxLength} characters."];
        }
    }
}
