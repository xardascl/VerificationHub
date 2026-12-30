using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IVerificationCaseService
{
    Task<Guid> CreateAsync(CreateVerificationCaseRequest request, CancellationToken cancellationToken);
    Task<VerificationCaseResponse?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<VerificationCaseResponse>> ListAsync(SearchQuery query,
        CancellationToken cancellationToken);
}
