using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnicaBackend.Application.Ports.Inbound;

namespace PruebaTecnicaBackend.Adapters.Inbound.Http;

public static class HttpRegistration
{
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";

    public static IServiceCollection AddHttpAdapter(this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddJsonOptions(o => ConfigureJson(o.JsonSerializerOptions))
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = BindingErrorsResponse);
        services.ConfigureHttpJsonOptions(o => ConfigureJson(o.SerializerOptions));
        return services;
    }

    public static void ConfigureJson(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(new ContractEnumConverterFactory());
        options.Converters.Add(new ColombiaInstantConverter());
    }

    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        app.Use(async (ctx, next) =>
        {
            var headers = ctx.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["Referrer-Policy"] = "no-referrer";
            headers["X-Frame-Options"] = "DENY";
            if (!ctx.Request.Path.StartsWithSegments("/swagger"))
                headers["Content-Security-Policy"] = ContentSecurityPolicy;
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                headers.CacheControl = "no-store";
                headers.Pragma = "no-cache";
            }
            await next();
        });
        return app;
    }

    private static IActionResult BindingErrorsResponse(ActionContext ctx)
    {
        var errors = ctx.ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .Select(kv => new FieldError(FieldName(kv.Key), "Valor ausente o con formato inválido."))
            .DistinctBy(e => e.Field)
            .ToList();
        if (errors.Count == 0)
            errors.Add(new FieldError("cuerpo", "La solicitud no es válida."));
        return new BadRequestObjectResult(ErrorsResponse.From(errors));
    }

    private static string FieldName(string key) =>
        key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : (string.IsNullOrEmpty(key) || key == "$" ? "cuerpo" : key);
}
