using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace PruebaTecnicaBackend.Adapters.Inbound.Http.Documentation;

public static class DocumentationRegistration
{
    private const string BearerScheme = "Bearer";
    private const string DocumentPath = "/openapi/v1.json";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(o =>
        {
            o.AddSchemaTransformer((schema, context, _) =>
            {
                var type = context.JsonTypeInfo.Type;
                var enumType = Nullable.GetUnderlyingType(type) ?? type;
                if (enumType.IsEnum && ContractEnums.Handles(enumType))
                {
                    schema.Type = enumType == type ? JsonSchemaType.String : JsonSchemaType.String | JsonSchemaType.Null;
                    schema.Enum = ContractEnums.NamesOf(enumType).Select(n => (JsonNode)JsonValue.Create(n)).ToList();
                }
                return Task.CompletedTask;
            });
            o.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "API de recolección de leche · Lácteos Río Suárez",
                    Version = "v1",
                    Description = "Corte vertical de la ruta R07: registro de recolecciones y carga del viaje. " +
                                  "Tokens de desarrollo: dev-recolector-r07, dev-coordinador-r07, dev-recolector-r03.",
                };
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    Description = "Token de sesión. Identifica usuario, rol y ruta.",
                };
                document.Security =
                [
                    new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, document)] = [] },
                ];
                return Task.CompletedTask;
            });
        });
        return services;
    }

    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        app.MapOpenApi(DocumentPath);
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint(DocumentPath, "Recolección v1");
            o.RoutePrefix = "swagger";
            o.DocumentTitle = "Recolección · Swagger";
        });
        return app;
    }
}
