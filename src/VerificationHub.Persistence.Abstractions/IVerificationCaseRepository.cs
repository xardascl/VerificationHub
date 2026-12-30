using VerificationHub.Queries;

namespace VerificationHub.Persistence.Abstractions;

public interface IVerificationCaseRepository
{
    Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken);
    Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<VerificationCase>> ListAsync(Query query, CancellationToken cancellationToken);
}
