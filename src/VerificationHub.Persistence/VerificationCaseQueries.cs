using VerificationHub.Persistence.Abstractions;
using VerificationHub.Common.Abstractions.SearchQuery;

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

    private static readonly IReadOnlyDictionary<string, ISearchQuerySortKey<VerificationCase>> Sorts =
        new Dictionary<string, ISearchQuerySortKey<VerificationCase>>
        {
            ["createdAt"] = new SearchQuerySortKey<VerificationCase, DateTime>(x => x.CreatedAt)
        };

    public static IOrderedQueryable<VerificationCase> Sort(IQueryable<VerificationCase> source, SearchQuery query) =>
        SearchQueryPipeline.ApplySort(source, query, Sorts, x => x.Id);

    public static IQueryable<VerificationCase> FilterStatus(IQueryable<VerificationCase> source, string value)
    {
        if (!Enum.TryParse<VerificationCaseStatus>(value, out var status) || Enum.GetName(status) != value)
            return source.Where(x => false);
        return source.Where(x => x.Status == status);
    }
}
