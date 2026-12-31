using VerificationHub.BusinessLogic.Abstractions.Models;

namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IPassportVerificationService
{
    Task<(PassportVerificationResult Result, bool Created)> CreateAsync(Guid key, PassportSubmission submission, CancellationToken token);
    Task<PassportVerificationResult?> CorrectAsync(Guid id, PassportSubmission submission, CancellationToken token);
    Task<PassportVerificationResult?> CheckAsync(Guid id, CancellationToken token);
}
