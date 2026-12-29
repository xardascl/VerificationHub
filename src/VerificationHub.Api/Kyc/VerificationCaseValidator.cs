using VerificationHub.Kyc;

namespace VerificationHub.Api.Kyc;

public sealed class VerificationCaseValidator : IVerificationCaseValidator
{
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
        else if (value.Trim().Length > VerificationCase.NameMaxLength)
        {
            errors[key] = ["The name must be at most 100 characters."];
        }
    }
}
