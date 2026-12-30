using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.Persistence;

public sealed class PostgresVerificationCaseRepository(VerificationDbContext db) : IVerificationCaseRepository
{
    private static readonly IReadOnlyDictionary<string, Func<IQueryable<VerificationCase>, string, IQueryable<VerificationCase>>> Filters =
        VerificationCaseQueries.CreateFilters(FilterName);

    public async Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken)
    {
        db.VerificationCases.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.VerificationCases.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<PagedResult<VerificationCase>> ListAsync(
        SearchQuery query, CancellationToken cancellationToken)
    {
        var matches = SearchQueryPipeline.ApplyFilters(db.VerificationCases.AsNoTracking(), query, Filters);
        var total = await matches.LongCountAsync(cancellationToken);
        var ordered = VerificationCaseQueries.Sort(matches, query);
        var items = await SearchQueryPipeline.ApplyPaging(ordered, query, total).ToListAsync(cancellationToken);
        return new PagedResult<VerificationCase>(items, total, query.Paging.Page, query.Paging.PageSize);
    }

    private static IQueryable<VerificationCase> FilterName(IQueryable<VerificationCase> source, string value)
    {
        var filter = NamePrefixSearch.Parse(value);
        if (!filter.CanMatch) return source.Where(x => false);
        if (filter.IsEmpty) return source;
        var pattern = filter.ToPostgresPattern();
        return source.Where(x =>
            Regex.IsMatch(x.LastName + " " + x.FirstName + (x.Patronymic == null ? "" : " " + x.Patronymic),
                pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline));
    }
}
