using System.Collections.Concurrent;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.Persistence;

public sealed class InMemoryVerificationCaseRepository : IVerificationCaseRepository
{
    private static readonly IReadOnlyDictionary<string, Func<IQueryable<VerificationCase>, string, IQueryable<VerificationCase>>> Filters =
        VerificationCaseQueries.CreateFilters(FilterName);

    private readonly ConcurrentDictionary<Guid, VerificationCase> cases = new();

    public void Replace(VerificationCase entity) => cases[entity.Id] = entity.Copy();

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

    public Task<PagedResult<VerificationCase>> ListAsync(
        SearchQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var matches = SearchQueryPipeline.ApplyFilters(cases.Values.AsQueryable(), query, Filters);
        var total = matches.LongCount();
        var ordered = VerificationCaseQueries.Sort(matches, query);
        var items = SearchQueryPipeline.ApplyPaging(ordered, query, total).ToArray();
        return Task.FromResult(new PagedResult<VerificationCase>(items, total, query.Paging.Page, query.Paging.PageSize));
    }

    private static IQueryable<VerificationCase> FilterName(IQueryable<VerificationCase> source, string value)
    {
        var filter = NamePrefixSearch.Parse(value);
        if (!filter.CanMatch) return source.Where(x => false);
        return filter.IsEmpty ? source : source.Where(x => filter.Matches(x.LastName, x.FirstName, x.Patronymic));
    }
}
