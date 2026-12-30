using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace VerificationHub.Host;

public sealed class SearchQueryExampleFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod != "POST" ||
            context.ApiDescription.RelativePath != "verification-cases/search" ||
            operation.RequestBody?.Content is null ||
            !operation.RequestBody.Content.TryGetValue("application/json", out var mediaType))
            return;

        mediaType.Example = JsonNode.Parse("""
            {
              "sort": [{ "fieldName": "createdAt", "sortDirection": "desc" }],
              "filter": [{ "fieldName": "search", "value": "Ex Anna" }],
              "paging": { "page": 1, "pageSize": 10 }
            }
            """);
    }
}
