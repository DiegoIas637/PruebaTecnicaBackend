using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Api;
using PruebaTecnicaBackend.Application;
using PruebaTecnicaBackend.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ReglasOptions>(builder.Configuration.GetSection(ReglasOptions.Seccion));
builder.Services.Configure<DatosOptions>(builder.Configuration.GetSection(DatosOptions.Seccion));
builder.Services.Configure<SesionesOptions>(builder.Configuration.GetSection(SesionesOptions.Seccion));

builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        // Contrato: propiedades en snake_case y enumeraciones en MAYUSCULAS_CON_GUION_BAJO (NO_RECOLECTADA, ALTURA_MINIMA).
        o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict; // "20.9" (texto) no es un número
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false));
        o.JsonSerializerOptions.Converters.Add(new InstanteColombiaConverter());
    })
    .ConfigureApiBehaviorOptions(o =>
    {
        // Cualquier fallo de binding (JSON mal formado, tipo erróneo, enum desconocido) sale con el mismo formato de errores por campo.
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var errores = ctx.ModelState
                .Where(kv => kv.Value is { Errors.Count: > 0 })
                .Select(kv => new ErrorCampo(NombreCampo(kv.Key), "Valor ausente o con formato inválido."))
                .DistinctBy(e => e.Campo)
                .ToList();
            if (errores.Count == 0) errores.Add(new ErrorCampo("cuerpo", "La solicitud no es válida."));
            return new BadRequestObjectResult(new ErroresDto(errores));
        };
    });

builder.Services.AddAuthentication(SesionSimuladaHandler.Esquema)
    .AddScheme<AuthenticationSchemeOptions, SesionSimuladaHandler>(SesionSimuladaHandler.Esquema, null);
builder.Services.AddAuthorization();

builder.Services.AddDbContext<AppDbContext>((sp, o) =>
    o.UseSqlite(sp.GetRequiredService<IConfiguration>().GetConnectionString("Principal")
                ?? "Data Source=App_Data/recoleccion.db;Default Timeout=30"));

builder.Services.AddSingleton(sp =>
{
    var datos = sp.GetRequiredService<IOptions<DatosOptions>>().Value;
    var raiz = sp.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
    return CatalogoJson.Cargar(Path.Combine(raiz, datos.RutaCatalogo));
});
builder.Services.AddSingleton<ICatalogo>(sp => sp.GetRequiredService<CatalogoJson>());
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CompuertaEscritura>();
builder.Services.AddScoped<IRepositorioViajes, RepositorioViajesEf>();
builder.Services.AddScoped<RegistrarRecoleccion>();
builder.Services.AddScoped<ConsultarRecolecciones>();
builder.Services.AddOpenApi();

var app = builder.Build();

await PrepararBaseDeDatosAsync(app);

app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["Referrer-Policy"] = "no-referrer";
    h["X-Frame-Options"] = "DENY";
    h["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
    if (ctx.Request.Path.StartsWithSegments("/api"))
    {
        // Datos personales (Ley 1581): ninguna respuesta de la API debe quedar en la caché del navegador ni de intermediarios.
        h.CacheControl = "no-store";
        h.Pragma = "no-cache";
    }
    await next();
});

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

static string NombreCampo(string clave) =>
    clave.StartsWith("$.", StringComparison.Ordinal) ? clave[2..] : (string.IsNullOrEmpty(clave) || clave == "$" ? "cuerpo" : clave);

static async Task PrepararBaseDeDatosAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<AppDbContext>();

    var cadena = new SqliteConnectionStringBuilder(db.Database.GetConnectionString());
    var directorio = Path.GetDirectoryName(Path.GetFullPath(cadena.DataSource));
    if (!string.IsNullOrEmpty(directorio)) Directory.CreateDirectory(directorio);

    await InicializadorBd.InicializarAsync(
        db,
        sp.GetRequiredService<CatalogoJson>(),
        sp.GetRequiredService<IOptions<DatosOptions>>().Value,
        sp.GetRequiredService<TimeProvider>());
}

public partial class Program;
