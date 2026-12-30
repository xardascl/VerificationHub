using VerificationHub.Persistence.Abstractions;
using VerificationHub.Queries;

namespace VerificationHub.Persistence;

internal static class VerificationCaseQueries
{
    public static IReadOnlyDictionary<string, Func<IQueryable<VerificationCase>, string, IQueryable<VerificationCase>>> CreateFilters(
        Func<IQueryable<VerificationCase>, string, IQueryable<VerificationCase>> filterName) =>
        new Dictionary<string, Func<IQueryable<VerificationCase>, string, IQueryable<VerificationCase>>>
        {
            [VerificationCaseFilterName.Search] = filterName,
            [VerificationCaseFilterName.Status] = FilterStatus
        };

    private static readonly IReadOnlyDictionary<string, IQuerySortKey<VerificationCase>> Sorts =
        new Dictionary<string, IQuerySortKey<VerificationCase>>
        {
            ["createdAt"] = new QuerySortKey<VerificationCase, DateTime>(x => x.CreatedAt)
        };

    public static IOrderedQueryable<VerificationCase> Sort(IQueryable<VerificationCase> source, Query query) =>
        QueryPipeline.ApplySort(source, query, Sorts, x => x.Id);

    public static IQueryable<VerificationCase> FilterStatus(IQueryable<VerificationCase> source, string value)
    {
        if (!Enum.TryParse<VerificationCaseStatus>(value, out var status) || Enum.GetName(status) != value)
            return source.Where(x => false);
        return source.Where(x => x.Status == status);
    }
}
