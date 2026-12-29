namespace VerificationHub.BusinessLogic.Kyc;

public interface IVerificationCaseService
{
    Task<Guid> CreateAsync(CreateVerificationCaseRequest request, CancellationToken cancellationToken);
    Task<VerificationCaseResponse?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<VerificationCaseResponse>> ListAsync(string? search, bool ascending,
        CancellationToken cancellationToken);
}
