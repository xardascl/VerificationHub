using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.Persistence.Abstractions;

public interface IVerificationCaseRepository
{
    Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken);
    Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<VerificationCase>> ListAsync(SearchQuery query, CancellationToken cancellationToken);
}
