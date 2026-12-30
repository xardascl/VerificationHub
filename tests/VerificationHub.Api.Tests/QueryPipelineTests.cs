using VerificationHub.Persistence;
using VerificationHub.Queries;

namespace VerificationHub.Api.Tests;

public sealed class QueryPipelineTests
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

    private static readonly Dictionary<string, IQuerySortKey<Item>> Sorts = new()
    {
        ["name"] = new QuerySortKey<Item, string>(x => x.Name),
        ["status"] = new QuerySortKey<Item, string>(x => x.Status)
    };

    [Fact]
    public void FiltersAndPaging_WithoutSort_UseDescendingId()
    {
        var query = new Query([], [new("name", "Anna"), new("status", "Open")], new QueryPaging(2, 2));
        var matches = QueryPipeline.ApplyFilters(Items.AsQueryable(), query, Filters);
        var total = matches.LongCount();
        var ordered = QueryPipeline.ApplySort(matches, query, Sorts, x => x.Id);
        var page = new PagedResult<Item>(QueryPipeline.ApplyPaging(ordered, query, total).ToArray(),
            total, query.Paging.Page, query.Paging.PageSize);
        Assert.Equal(4, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(new[] { 4, 1 }, page.Items.Select(x => x.Id));
    }

    [Fact]
    public void MultipleSorts_RespectDirections_ThenDescendingId()
    {
        var query = new Query([new("status", SortDirection.Desc), new("name", SortDirection.Asc)],
            [], new QueryPaging(1, 10));
        var ordered = QueryPipeline.ApplySort(Items.AsQueryable(), query, Sorts, x => x.Id);
        Assert.Equal(new[] { 6, 5, 4, 1, 2, 3 }, ordered.Select(x => x.Id));
    }
}
