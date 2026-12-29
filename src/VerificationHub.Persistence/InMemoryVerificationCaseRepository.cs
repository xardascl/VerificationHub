using System.Collections.Concurrent;
using VerificationHub.Persistence.Abstractions;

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

    public Task<IReadOnlyList<VerificationCase>> ListAsync(
        VerificationCaseQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var matches = cases.Values.AsEnumerable();
        var filter = NamePrefixSearch.Parse(query.Search);
        if (!filter.CanMatch) matches = [];
        else if (!filter.IsEmpty)
            matches = matches.Where(x => filter.Matches(x.LastName, x.FirstName, x.Patronymic));
        var ordered = query.Ascending ? matches.OrderBy(x => x.CreatedAt) : matches.OrderByDescending(x => x.CreatedAt);
        return Task.FromResult<IReadOnlyList<VerificationCase>>(ordered.ThenByDescending(x => x.Id).ToArray());
    }
}
