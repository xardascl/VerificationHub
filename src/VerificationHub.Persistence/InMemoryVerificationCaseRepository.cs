using System.Collections.Concurrent;
using VerificationHub.Kyc;

namespace VerificationHub.Persistence;

public sealed class InMemoryVerificationCaseRepository : IVerificationCaseRepository
{
    private readonly ConcurrentDictionary<Guid, VerificationCase> cases = new();

    public Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!cases.TryAdd(entity.Id, entity))
            throw new InvalidOperationException("Duplicate verification case ID.");
        return Task.CompletedTask;
    }

    public Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(cases.GetValueOrDefault(id));
    }
}
