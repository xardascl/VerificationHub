namespace VerificationHub.BusinessLogic.Abstractions.Models;

public sealed record ListVerificationCasesRequest(string? Search = null, bool Ascending = false);
