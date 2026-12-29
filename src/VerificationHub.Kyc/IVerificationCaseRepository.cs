namespace VerificationHub.Kyc;

public interface IVerificationCaseRepository
{
    Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken);
    Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<VerificationCase>> ListAsync(string? search, bool ascending, CancellationToken cancellationToken);
}
