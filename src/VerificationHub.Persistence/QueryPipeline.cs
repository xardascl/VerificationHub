using System.Linq.Expressions;
using VerificationHub.Queries;

namespace VerificationHub.Persistence;

public static class QueryPipeline
{
    public static IQueryable<T> ApplyFilters<T>(IQueryable<T> source, IFilterable query,
        IReadOnlyDictionary<string, Func<IQueryable<T>, string, IQueryable<T>>> allowedFilters)
    {
        foreach (var filter in query.Filters)
        {
            if (!allowedFilters.TryGetValue(filter.FieldName, out var apply))
                throw new ArgumentException($"Unknown filter field: {filter.FieldName}.", nameof(query));
            source = apply(source, filter.Value);
        }
        return source;
    }

    public static IOrderedQueryable<T> ApplySort<T, TId>(IQueryable<T> source, ISortable query,
        IReadOnlyDictionary<string, Func<IQueryable<T>, SortDirection, IOrderedQueryable<T>>> allowedSorts,
        Expression<Func<T, TId>> id)
    {
        var sort = query.Sort;
        if (sort is null) return source.OrderByDescending(id);
        if (!Enum.IsDefined(sort.SortDirection) || !allowedSorts.TryGetValue(sort.FieldName, out var apply))
            throw new ArgumentException("Invalid sort.", nameof(query));
        return apply(source, sort.SortDirection).ThenByDescending(id);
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
