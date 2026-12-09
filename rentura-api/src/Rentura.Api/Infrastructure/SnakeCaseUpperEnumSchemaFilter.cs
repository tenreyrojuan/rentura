using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Rentura.Api.Infrastructure;

internal sealed class SnakeCaseUpperEnumSchemaFilter : ISchemaFilter
{
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (!context.Type.IsEnum || schema is not OpenApiSchema concreteSchema)
        {
            return;
        }

        concreteSchema.Type = JsonSchemaType.String;
        concreteSchema.Format = null;
        concreteSchema.Enum = Enum
            .GetNames(context.Type)
            .Select(name => (JsonNode)JsonValue.Create(JsonNamingPolicy.SnakeCaseUpper.ConvertName(name))!)
            .ToList();
    }
}
