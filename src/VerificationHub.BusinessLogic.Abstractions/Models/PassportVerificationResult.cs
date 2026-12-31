namespace VerificationHub.BusinessLogic.Abstractions.Models;

public sealed record PassportVerificationResult(Guid Id, string Status, IReadOnlyList<string> Issues);
