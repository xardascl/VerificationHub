using System.Text.Json.Serialization;

namespace VerificationHub.Common.Abstractions.SearchQuery;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SearchQuerySort(
    [property: JsonRequired] string FieldName,
    [property: JsonRequired] SearchQuerySortDirection SortDirection);
