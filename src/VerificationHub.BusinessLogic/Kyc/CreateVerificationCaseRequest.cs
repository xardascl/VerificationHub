namespace VerificationHub.BusinessLogic.Kyc;

public sealed record CreateVerificationCaseRequest(
    string? FirstName, string? LastName, string? Patronymic, DateOnly? DateOfBirth);
