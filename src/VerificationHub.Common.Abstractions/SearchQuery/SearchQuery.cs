using System.Text.Json.Serialization;

namespace VerificationHub.Common.Abstractions.SearchQuery;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SearchQuery : ISortable, IFilterable, IWithPaging
{
    public SearchQuery() { }

    public SearchQuery(IReadOnlyList<SearchQuerySort> sort, IReadOnlyList<SearchQueryFilter> filter, SearchQueryPaging paging)
    {
        Sort = sort;
        Filter = filter;
        Paging = paging;
    }

    public IReadOnlyList<SearchQuerySort> Sort { get; init; } = [];
    public IReadOnlyList<SearchQueryFilter> Filter { get; init; } = [];
    public SearchQueryPaging Paging { get; init; } = new(1, 10);
}
