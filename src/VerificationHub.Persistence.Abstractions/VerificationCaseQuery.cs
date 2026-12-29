using VerificationHub.Queries;

namespace VerificationHub.Persistence.Abstractions;

public sealed record VerificationCaseQuery(QuerySort? Sort, IReadOnlyList<QueryFilter> Filters, QueryPaging Paging)
    : ISortable, IFilterable, IWithPaging;
