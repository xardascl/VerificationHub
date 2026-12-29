using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Queries;

namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IVerificationCaseService
{
    Task<Guid> CreateAsync(CreateVerificationCaseRequest request, CancellationToken cancellationToken);
    Task<VerificationCaseResponse?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<VerificationCaseResponse>> ListAsync(ListVerificationCasesRequest request,
        CancellationToken cancellationToken);
}
