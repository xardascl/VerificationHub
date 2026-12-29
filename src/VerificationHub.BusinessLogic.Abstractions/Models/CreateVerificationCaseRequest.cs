namespace VerificationHub.BusinessLogic.Abstractions.Models;

public sealed record CreateVerificationCaseRequest(
    string? FirstName, string? LastName, string? Patronymic, DateOnly? DateOfBirth);
