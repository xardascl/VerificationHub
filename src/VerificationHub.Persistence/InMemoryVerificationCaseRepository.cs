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
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                $"{x.LastName} {x.FirstName} {x.Patronymic}".TrimEnd().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                $"{x.FirstName} {x.LastName} {x.Patronymic}".TrimEnd().Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        var ordered = ascending ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt);
        return Task.FromResult<IReadOnlyList<VerificationCase>>(ordered.ThenByDescending(x => x.Id).ToArray());
    }
}
