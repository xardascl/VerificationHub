using VerificationHub.Queries;

namespace VerificationHub.Persistence;

public interface IQuerySortKey<T>
{
    IOrderedQueryable<T> Order(IQueryable<T> source, SortDirection direction);
    IOrderedQueryable<T> Then(IOrderedQueryable<T> source, SortDirection direction);
}
