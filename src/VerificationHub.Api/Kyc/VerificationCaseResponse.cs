namespace VerificationHub.Api.Kyc;

public sealed record VerificationCaseResponse(
    Guid Id, string FirstName, string LastName, string? Patronymic, DateOnly DateOfBirth,
    string Status, DateTime CreatedAt);
