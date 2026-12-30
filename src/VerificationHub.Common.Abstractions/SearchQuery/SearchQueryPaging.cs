using System.Text.Json.Serialization;

namespace VerificationHub.Common.Abstractions.SearchQuery;

[JsonNumberHandling(JsonNumberHandling.Strict)]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SearchQueryPaging(int Page = 1, int PageSize = 10);
