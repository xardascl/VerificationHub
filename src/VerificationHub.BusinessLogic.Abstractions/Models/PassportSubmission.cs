namespace VerificationHub.BusinessLogic.Abstractions.Models;

public sealed record PassportSubmission(string FirstName, string LastName, string? Patronymic,
    DateOnly DateOfBirth, string PassportSeries, string PassportNumber, DateOnly IssuedAt,
    string IssuedBy, string DivisionCode, byte[] Document);
