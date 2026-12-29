namespace VerificationHub.BusinessLogic.Abstractions.Models;

public sealed record ListVerificationCasesParameters(
    string? Search = null, string? FieldName = null, string? SortDirection = null, int? Page = null, int? PageSize = null,
    string? Status = null);
