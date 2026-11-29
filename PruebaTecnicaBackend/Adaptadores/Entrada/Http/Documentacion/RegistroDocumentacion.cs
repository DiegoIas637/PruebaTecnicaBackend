using Microsoft.OpenApi;

namespace PruebaTecnicaBackend.Adaptadores.Entrada.Http.Documentacion;

public static class RegistroDocumentacion
{
    private const string EsquemaBearer = "Bearer";
    private const string RutaDocumento = "/openapi/v1.json";

    public static IServiceCollection AgregarDocumentacionApi(this IServiceCollection services)
    {
        services.AddOpenApi(o => o.AddDocumentTransformer((documento, _, _) =>
        {
            documento.Info = new OpenApiInfo
            {
                Title = "API de recolección de leche · Lácteos Río Suárez",
                Version = "v1",
                Description = "Corte vertical de la ruta R07: registro de recolecciones y carga del viaje. " +
                              "Tokens de desarrollo: dev-recolector-r07, dev-coordinador-r07, dev-recolector-r03.",
            };
            documento.Components ??= new OpenApiComponents();
            documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            documento.Components.SecuritySchemes[EsquemaBearer] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                Description = "Token de sesión. Identifica usuario, rol y ruta.",
            };
            documento.Security =
            [
                new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(EsquemaBearer, documento)] = [] },
            ];
            return Task.CompletedTask;
        }));
        return services;
    }

    public static WebApplication UsarDocumentacionApi(this WebApplication app)
    {
        app.MapOpenApi(RutaDocumento);
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint(RutaDocumento, "Recolección v1");
            o.RoutePrefix = "swagger";
            o.DocumentTitle = "Recolección · Swagger";
        });
        return app;
    }
}
