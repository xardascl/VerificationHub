using Microsoft.AspNetCore.Mvc;

namespace VerificationHub.Api.Kyc;

public sealed class VerificationCaseListParameters
{
    [FromQuery(Name = "search")]
    public string? Search { get; init; }
    [FromQuery(Name = "status")]
    public string? Status { get; init; }
    [FromQuery(Name = "fieldName")]
    public string? FieldName { get; init; }
    [FromQuery(Name = "sortDirection")]
    public string? SortDirection { get; init; }
    [FromQuery(Name = "page")]
    public int? Page { get; init; }
    [FromQuery(Name = "pageSize")]
    public int? PageSize { get; init; }
}
