using VerificationHub.Persistence;
using VerificationHub.Queries;

namespace VerificationHub.Api.Tests;

public sealed class QueryPipelineTests
{
    private sealed record Item(int Id, string Name, string Status);
    private sealed record Query(IReadOnlyList<QueryFilter> Filters, QueryPaging Paging, QuerySort? Sort = null)
        : IFilterable, IWithPaging, ISortable;

    [Fact]
    public void FiltersAndPaging_WithoutSort_UseDescendingId()
    {
        var source = new[]
        {
            new Item(1, "Anna", "Open"), new Item(2, "Boris", "Open"),
            new Item(3, "Anna", "Closed"), new Item(4, "Anna", "Open"),
            new Item(5, "Anna", "Open"), new Item(6, "Anna", "Open")
        }.AsQueryable();
        var query = new Query([new("name", "Anna"), new("status", "Open")], new QueryPaging(2, 2));
        var filters = new Dictionary<string, Func<IQueryable<Item>, string, IQueryable<Item>>>
        {
            ["name"] = (items, value) => items.Where(x => x.Name == value),
            ["status"] = (items, value) => items.Where(x => x.Status == value)
        };
        var sorts = new Dictionary<string, Func<IQueryable<Item>, SortDirection, IOrderedQueryable<Item>>>();
        var matches = QueryPipeline.ApplyFilters(source, query, filters);
        var total = matches.LongCount();
        var ordered = QueryPipeline.ApplySort(matches, query, sorts, x => x.Id);
        var page = new PagedResult<Item>(QueryPipeline.ApplyPaging(ordered, query, total).ToArray(),
            total, query.Paging.Page, query.Paging.PageSize);

        Assert.Equal(4, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(new[] { 4, 1 }, page.Items.Select(x => x.Id));
    }
}
