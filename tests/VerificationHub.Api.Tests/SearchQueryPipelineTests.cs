using VerificationHub.Persistence;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.Api.Tests;

public sealed class SearchQueryPipelineTests
{
    private sealed record Item(int Id, string Name, string Status);

    private static readonly Item[] Items =
    [
        new(1, "Anna", "Open"), new(2, "Boris", "Open"), new(3, "Anna", "Closed"),
        new(4, "Anna", "Open"), new(5, "Anna", "Open"), new(6, "Anna", "Open")
    ];

    private static readonly Dictionary<string, Func<IQueryable<Item>, string, IQueryable<Item>>> Filters = new()
    {
        ["name"] = (items, value) => items.Where(x => x.Name == value),
        ["status"] = (items, value) => items.Where(x => x.Status == value)
    };

    private static readonly Dictionary<string, ISearchQuerySortKey<Item>> Sorts = new()
    {
        ["name"] = new SearchQuerySortKey<Item, string>(x => x.Name),
        ["status"] = new SearchQuerySortKey<Item, string>(x => x.Status)
    };

    [Fact]
    public void FiltersAndPaging_WithoutSort_UseDescendingId()
    {
        var query = new SearchQuery([], [new("name", "Anna"), new("status", "Open")], new SearchQueryPaging(2, 2));
        var matches = SearchQueryPipeline.ApplyFilters(Items.AsQueryable(), query, Filters);
        var total = matches.LongCount();
        var ordered = SearchQueryPipeline.ApplySort(matches, query, Sorts, x => x.Id);
        var page = new PagedResult<Item>(SearchQueryPipeline.ApplyPaging(ordered, query, total).ToArray(),
            total, query.Paging.Page, query.Paging.PageSize);
        Assert.Equal(4, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(new[] { 4, 1 }, page.Items.Select(x => x.Id));
    }

    [Fact]
    public void MultipleSorts_RespectDirections_ThenDescendingId()
    {
        var query = new SearchQuery([new("status", SearchQuerySortDirection.Desc), new("name", SearchQuerySortDirection.Asc)],
            [], new SearchQueryPaging(1, 10));
        var ordered = SearchQueryPipeline.ApplySort(Items.AsQueryable(), query, Sorts, x => x.Id);
        Assert.Equal(new[] { 6, 5, 4, 1, 2, 3 }, ordered.Select(x => x.Id));
    }
}
