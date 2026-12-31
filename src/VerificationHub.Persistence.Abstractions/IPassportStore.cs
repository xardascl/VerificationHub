namespace VerificationHub.Persistence.Abstractions;

public sealed record PassportSnapshot(VerificationCase Case, PassportDocument Document);

public interface IPassportStore
{
    Task<PassportSnapshot> CreateAsync(VerificationCase entity, PassportDocument document, CancellationToken cancellationToken);
    Task<PassportSnapshot?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SaveAsync(PassportSnapshot snapshot, long expectedRevision, CancellationToken cancellationToken);
}
