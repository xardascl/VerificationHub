using VerificationHub.Queries;

namespace VerificationHub.BusinessLogic.Abstractions.Models;

public sealed record ListVerificationCasesRequest(QuerySort? Sort, IReadOnlyList<QueryFilter> Filters, QueryPaging Paging);
