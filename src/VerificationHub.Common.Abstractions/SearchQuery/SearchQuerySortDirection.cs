using System.Text.Json;
using System.Text.Json.Serialization;

namespace VerificationHub.Common.Abstractions.SearchQuery;

[JsonConverter(typeof(SearchQuerySortDirectionConverter))]
public enum SearchQuerySortDirection { Asc, Desc }

public sealed class SearchQuerySortDirectionConverter : JsonConverter<SearchQuerySortDirection>
{
    public override SearchQuerySortDirection Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String) throw new JsonException("Expected asc or desc.");
        return reader.GetString()?.ToLowerInvariant() switch
        {
            "asc" => SearchQuerySortDirection.Asc,
            "desc" => SearchQuerySortDirection.Desc,
            _ => throw new JsonException("Expected asc or desc.")
        };
    }

    public override void Write(Utf8JsonWriter writer, SearchQuerySortDirection value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value switch
        {
            SearchQuerySortDirection.Asc => "asc",
            SearchQuerySortDirection.Desc => "desc",
            _ => throw new JsonException("Invalid sort direction.")
        });
}
