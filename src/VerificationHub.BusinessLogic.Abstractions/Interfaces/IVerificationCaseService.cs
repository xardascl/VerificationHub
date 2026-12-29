using VerificationHub.BusinessLogic.Abstractions.Models;

namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IVerificationCaseService
{
    Task<Guid> CreateAsync(CreateVerificationCaseRequest request, CancellationToken cancellationToken);
    Task<VerificationCaseResponse?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<VerificationCaseResponse>> ListAsync(ListVerificationCasesRequest request,
        CancellationToken cancellationToken);
}
