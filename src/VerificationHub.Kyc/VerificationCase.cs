namespace VerificationHub.Kyc;

public sealed class VerificationCase
{
    public const int NameMaxLength = 100;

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
}
