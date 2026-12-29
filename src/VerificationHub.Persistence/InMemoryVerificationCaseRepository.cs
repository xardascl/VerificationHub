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

    public Task<IReadOnlyList<VerificationCase>> ListAsync(string? search, bool ascending, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = cases.Values.AsEnumerable();
        var filter = NamePrefixSearch.Parse(search);
        if (!filter.CanMatch) query = [];
        else if (!filter.IsEmpty)
            query = query.Where(x => filter.Matches(x.LastName, x.FirstName, x.Patronymic));
        var ordered = ascending ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt);
        return Task.FromResult<IReadOnlyList<VerificationCase>>(ordered.ThenByDescending(x => x.Id).ToArray());
    }
}
