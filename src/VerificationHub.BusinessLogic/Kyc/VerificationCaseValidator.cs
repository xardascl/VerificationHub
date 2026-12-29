using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Queries;

namespace VerificationHub.BusinessLogic.Kyc;

public sealed class VerificationCaseValidator : IVerificationCaseValidator
{
    public Dictionary<string, string[]> ValidateList(ListVerificationCasesParameters parameters,
        out ListVerificationCasesRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var direction = parameters.SortDirection?.Trim().ToLowerInvariant() ?? "desc";
        var field = parameters.FieldName ?? "createdAt";
        var page = parameters.Page ?? 1;
        var size = parameters.PageSize ?? 10;
        if (field != "createdAt") errors["fieldName"] = ["Use createdAt."];
        if (direction is not ("asc" or "desc")) errors["sortDirection"] = ["Use asc or desc."];
        if (page < 1) errors["page"] = ["Page must be at least 1."];
        if (size is not (10 or 20 or 50 or 100)) errors["pageSize"] = ["Use 10, 20, 50 or 100."];
        if (parameters.Status is not null && parameters.Status != nameof(VerificationCaseStatus.Draft))
            errors["status"] = ["Use Draft."];
        var filters = new List<QueryFilter>();
        if (!string.IsNullOrWhiteSpace(parameters.Search)) filters.Add(new("search", parameters.Search.Trim()));
        if (parameters.Status == nameof(VerificationCaseStatus.Draft)) filters.Add(new("status", parameters.Status));
        request = new(new QuerySort(field, direction == "asc" ? SortDirection.Asc : SortDirection.Desc),
            filters, new QueryPaging(page, size));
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
