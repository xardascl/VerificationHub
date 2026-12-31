namespace VerificationHub.Persistence.Abstractions;

public sealed class VerificationCase
{
    private VerificationCase() { }

    public VerificationCase(string firstName, string lastName, string? patronymic, DateOnly dateOfBirth)
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        FirstName = firstName;
        LastName = lastName;
        Patronymic = patronymic;
        DateOfBirth = dateOfBirth;
        Status = VerificationCaseStatus.Draft;
    }

    public Guid Id { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string? Patronymic { get; private set; }
    public DateOnly DateOfBirth { get; private set; }
    public VerificationCaseStatus Status { get; private set; }

    public void BeginDocumentCheck(string firstName, string lastName, string? patronymic, DateOnly dateOfBirth)
    {
        if (Status is not (VerificationCaseStatus.Draft or VerificationCaseStatus.NeedsCorrection))
            throw new InvalidOperationException("Case cannot be submitted.");
        FirstName = firstName;
        LastName = lastName;
        Patronymic = patronymic;
        DateOfBirth = dateOfBirth;
        Status = VerificationCaseStatus.PendingDocumentCheck;
    }

    public void CompleteDocumentCheck(bool verified)
    {
        if (Status != VerificationCaseStatus.PendingDocumentCheck)
            throw new InvalidOperationException("Case is not pending.");
        Status = verified ? VerificationCaseStatus.DocumentVerified : VerificationCaseStatus.NeedsCorrection;
    }

    public VerificationCase Copy() => (VerificationCase)MemberwiseClone();
}
