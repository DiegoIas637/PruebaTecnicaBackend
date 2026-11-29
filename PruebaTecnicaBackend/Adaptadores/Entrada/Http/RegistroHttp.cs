using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnicaBackend.Aplicacion.Puertos.Entrada;

namespace PruebaTecnicaBackend.Adaptadores.Entrada.Http;

public static class RegistroHttp
{
    private const string PoliticaContenido =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";

    public static IServiceCollection AgregarAdaptadorHttp(this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddJsonOptions(o => ConfigurarJson(o.JsonSerializerOptions))
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = RespuestaErroresDeBinding);
        services.ConfigureHttpJsonOptions(o => ConfigurarJson(o.SerializerOptions));
        return services;
    }

    public static void ConfigurarJson(JsonSerializerOptions opciones)
    {
        opciones.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        opciones.NumberHandling = JsonNumberHandling.Strict;
        opciones.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false));
        opciones.Converters.Add(new InstanteColombiaConverter());
    }

    public static WebApplication UsarCabecerasDeSeguridad(this WebApplication app)
    {
        app.Use(async (ctx, next) =>
        {
            var h = ctx.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["Referrer-Policy"] = "no-referrer";
            h["X-Frame-Options"] = "DENY";
            if (!ctx.Request.Path.StartsWithSegments("/swagger"))
                h["Content-Security-Policy"] = PoliticaContenido;
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                h.CacheControl = "no-store";
                h.Pragma = "no-cache";
            }
            await next();
        });
        return app;
    }

    private static IActionResult RespuestaErroresDeBinding(ActionContext ctx)
    {
        var errores = ctx.ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .Select(kv => new ErrorCampo(NombreCampo(kv.Key), "Valor ausente o con formato inválido."))
            .DistinctBy(e => e.Campo)
            .ToList();
        if (errores.Count == 0)
            errores.Add(new ErrorCampo("cuerpo", "La solicitud no es válida."));
        return new BadRequestObjectResult(new ErroresDto(errores));
    }

    private static string NombreCampo(string clave) =>
        clave.StartsWith("$.", StringComparison.Ordinal) ? clave[2..] : (string.IsNullOrEmpty(clave) || clave == "$" ? "cuerpo" : clave);
}
