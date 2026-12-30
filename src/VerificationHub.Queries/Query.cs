namespace VerificationHub.Queries;

public sealed record Query(IReadOnlyList<QuerySort> Sort, IReadOnlyList<QueryFilter> Filter, QueryPaging Paging)
    : ISortable, IFilterable, IWithPaging;
