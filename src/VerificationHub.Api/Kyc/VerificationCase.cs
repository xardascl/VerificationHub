namespace VerificationHub.Api.Kyc;

public enum VerificationCaseStatus
{
    Draft
}

public sealed class VerificationCase
{
    private VerificationCase() { }

    internal VerificationCase(string firstName, string lastName, string? patronymic, DateOnly dateOfBirth)
    {
        Id = Guid.NewGuid();
        FirstName = firstName;
        LastName = lastName;
        Patronymic = patronymic;
        DateOfBirth = dateOfBirth;
        Status = VerificationCaseStatus.Draft;
    }

    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string? Patronymic { get; private set; }
    public DateOnly DateOfBirth { get; private set; }
    public VerificationCaseStatus Status { get; private set; }
}
