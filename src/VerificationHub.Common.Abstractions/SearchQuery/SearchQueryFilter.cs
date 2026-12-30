using System.Text.Json.Serialization;

namespace VerificationHub.Common.Abstractions.SearchQuery;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SearchQueryFilter([property: JsonRequired] string FieldName, [property: JsonRequired] string Value);
