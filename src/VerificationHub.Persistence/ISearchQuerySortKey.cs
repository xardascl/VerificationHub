using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.Persistence;

public interface ISearchQuerySortKey<T>
{
    IOrderedQueryable<T> Order(IQueryable<T> source, SearchQuerySortDirection direction);
    IOrderedQueryable<T> Then(IOrderedQueryable<T> source, SearchQuerySortDirection direction);
}
