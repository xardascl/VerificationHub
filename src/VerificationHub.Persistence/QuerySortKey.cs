using System.Linq.Expressions;
using VerificationHub.Queries;

namespace VerificationHub.Persistence;

public sealed class QuerySortKey<T, TKey>(Expression<Func<T, TKey>> key) : IQuerySortKey<T>
{
    public IOrderedQueryable<T> Order(IQueryable<T> source, SortDirection direction) =>
        direction == SortDirection.Asc ? source.OrderBy(key) : source.OrderByDescending(key);

    public IOrderedQueryable<T> Then(IOrderedQueryable<T> source, SortDirection direction) =>
        direction == SortDirection.Asc ? source.ThenBy(key) : source.ThenByDescending(key);
}
