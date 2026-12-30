using System.Linq.Expressions;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.Persistence;

public sealed class SearchQuerySortKey<T, TKey>(Expression<Func<T, TKey>> key) : ISearchQuerySortKey<T>
{
    public IOrderedQueryable<T> Order(IQueryable<T> source, SearchQuerySortDirection direction) =>
        direction == SearchQuerySortDirection.Asc ? source.OrderBy(key) : source.OrderByDescending(key);

    public IOrderedQueryable<T> Then(IOrderedQueryable<T> source, SearchQuerySortDirection direction) =>
        direction == SearchQuerySortDirection.Asc ? source.ThenBy(key) : source.ThenByDescending(key);
}
