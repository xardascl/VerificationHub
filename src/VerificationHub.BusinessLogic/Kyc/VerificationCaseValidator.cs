using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.BusinessLogic.Kyc;

public sealed class VerificationCaseValidator : IVerificationCaseValidator
{
    public Dictionary<string, string[]> ValidateList(SearchQuery query)
    {
        var errors = new Dictionary<string, string[]>();
        if (query.Sort is null || query.Filter is null || query.Paging is null)
        {
            errors["query"] = ["Sort, filter and paging cannot be null."];
            return errors;
        }
        var sortFields = new HashSet<string>(StringComparer.Ordinal);
        foreach (var sort in query.Sort)
        {
            if (sort is null || sort.FieldName is null)
            {
                errors["sort"] = ["Sort entries and fieldName cannot be null."];
                continue;
            }
            if (sort.FieldName != "createdAt")
                errors["fieldName"] = ["Use createdAt."];
            else if (!sortFields.Add(sort.FieldName))
                errors["fieldName"] = ["Duplicate sort field."];
            if (sort.SortDirection is not (SearchQuerySortDirection.Asc or SearchQuerySortDirection.Desc))
                errors["sortDirection"] = ["Use asc or desc."];
        }

        var filterFields = new HashSet<string>(StringComparer.Ordinal);
        foreach (var filter in query.Filter)
        {
            if (filter is null || filter.FieldName is null || filter.Value is null)
            {
                errors["filter"] = ["Filter entries, fieldName and value cannot be null."];
                continue;
            }
            if (filter.FieldName is not ("search" or "status") || !filterFields.Add(filter.FieldName))
                errors["filter"] = ["Use each supported filter once: search, status."];
            if (filter.FieldName == "status" && !Enum.GetNames<VerificationCaseStatus>().Contains(filter.Value, StringComparer.Ordinal))
                errors["status"] = ["Use a supported case status."];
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
