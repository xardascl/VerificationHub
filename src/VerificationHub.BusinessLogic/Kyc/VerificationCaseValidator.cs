using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Queries;

namespace VerificationHub.BusinessLogic.Kyc;

public sealed class VerificationCaseValidator : IVerificationCaseValidator
{
    public Dictionary<string, string[]> ValidateList(Query query)
    {
        var errors = new Dictionary<string, string[]>();
        var sortFields = new HashSet<string>(StringComparer.Ordinal);
        foreach (var sort in query.Sort)
        {
            if (sort.FieldName != "createdAt")
                errors["fieldName"] = ["Use createdAt."];
            else if (!sortFields.Add(sort.FieldName))
                errors["fieldName"] = ["Duplicate sort field."];
            if (sort.SortDirection is not (SortDirection.Asc or SortDirection.Desc))
                errors["sortDirection"] = ["Use asc or desc."];
        }

        var filterFields = new HashSet<string>(StringComparer.Ordinal);
        foreach (var filter in query.Filter)
        {
            if (filter.FieldName is not ("search" or "status") || !filterFields.Add(filter.FieldName))
                errors["filter"] = ["Use each supported filter once: search, status."];
            if (filter.FieldName == "status" && filter.Value != nameof(VerificationCaseStatus.Draft))
                errors["status"] = ["Use Draft."];
        }
        if (query.Paging.Page < 1) errors["page"] = ["Page must be at least 1."];
        if (query.Paging.PageSize is not (10 or 20 or 50 or 100))
            errors["pageSize"] = ["Use 10, 20, 50 or 100."];
        return errors;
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
