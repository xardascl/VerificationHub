using System.Linq.Expressions;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.Persistence;

public static class SearchQueryPipeline
{
    public static IQueryable<T> ApplyFilters<T>(IQueryable<T> source, IFilterable query,
        IReadOnlyDictionary<string, Func<IQueryable<T>, string, IQueryable<T>>> allowedFilters)
    {
        foreach (var filter in query.Filter)
        {
            if (!allowedFilters.TryGetValue(filter.FieldName, out var apply))
                throw new ArgumentException($"Unknown filter field: {filter.FieldName}.", nameof(query));
            source = apply(source, filter.Value);
        }
        return source;
    }

    public static IOrderedQueryable<T> ApplySort<T, TId>(IQueryable<T> source, ISortable query,
        IReadOnlyDictionary<string, ISearchQuerySortKey<T>> allowedSorts,
        Expression<Func<T, TId>> id)
    {
        IOrderedQueryable<T>? ordered = null;
        foreach (var sort in query.Sort)
        {
            if (sort.SortDirection is not (SearchQuerySortDirection.Asc or SearchQuerySortDirection.Desc) ||
                !allowedSorts.TryGetValue(sort.FieldName, out var key))
                throw new ArgumentException("Invalid sort.", nameof(query));
            ordered = ordered is null ? key.Order(source, sort.SortDirection) : key.Then(ordered, sort.SortDirection);
        }
        return ordered is null ? source.OrderByDescending(id) : ordered.ThenByDescending(id);
    }

    public static IQueryable<T> ApplyPaging<T>(IQueryable<T> source, IWithPaging query, long totalCount)
    {
        var paging = query.Paging;
        if (paging.Page < 1 || paging.PageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(query), "Page and page size must be positive.");
        long offset = ((long)paging.Page - 1) * paging.PageSize;
        if (offset >= totalCount) return source.Take(0);
        // IQueryable.Skip accepts int. Chunk only when the matching set exceeds that limit.
        while (offset > int.MaxValue)
        {
            source = source.Skip(int.MaxValue);
            offset -= int.MaxValue;
        }
        return source.Skip((int)offset).Take(paging.PageSize);
    }
}
