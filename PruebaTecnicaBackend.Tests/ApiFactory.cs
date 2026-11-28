using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace PruebaTecnicaBackend.Tests;

/// <summary>
/// API real en memoria con SQLite en un archivo temporal propio, el viaje V-R07-1119 sembrado y el reloj fijo
/// en 2026-11-19 09:40 (hora de Colombia), la hora de consulta del enunciado.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);

    private readonly string _archivoBd = Path.Combine(Path.GetTempPath(), $"recolecciones-{Guid.NewGuid():N}.db");

    public FakeTimeProvider Reloj { get; } = new(new DateTimeOffset(2026, 11, 19, 9, 40, 0, Colombia));

    public Dictionary<string, string?> Ajustes { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development"); // tokens de ejemplo y datos demo (appsettings.Development.json)
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Principal"] = $"Data Source={_archivoBd};Default Timeout=30",
            });
            cfg.AddInMemoryCollection(Ajustes);
        });
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(Reloj);
        });
    }

    public HttpClient Cliente(string? token)
    {
        var c = CreateClient();
        if (token is not null) c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    public HttpClient Recolector() => Cliente(Tokens.RecolectorR07);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        foreach (var f in new[] { _archivoBd, _archivoBd + "-wal", _archivoBd + "-shm" })
        {
            try { File.Delete(f); } catch (IOException) { /* SQLite aún puede tener el archivo abierto; es temporal */ }
        }
    }
}

public static class Tokens
{
    public const string RecolectorR07 = "dev-recolector-r07";
    public const string CoordinadorR07 = "dev-coordinador-r07";
    public const string RecolectorR03 = "dev-recolector-r03";
}

public static class Api
{
    public const string Viaje = "V-R07-1119";
    public static string RutaRecolecciones(string viaje = Viaje) => $"/api/v1/viajes/{viaje}/recolecciones";

    public static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    /// <summary>Cuerpo del POST tal como lo manda la tablet. Los instantes van en hora de Colombia.</summary>
    public static string Cuerpo(string tanque, string altura, string temperatura, string antibiotico, string fin, string registrada) => $$"""
        {
          "tanque": "{{tanque}}",
          "altura_cm": {{altura}},
          "temperatura_c": {{temperatura}},
          "antibiotico": "{{antibiotico}}",
          "medicion_fin": "2026-11-19T{{fin}}:00-05:00",
          "registrada_en": "2026-11-19T{{registrada}}:00-05:00"
        }
        """;

    public static async Task<JsonElement> Leer(HttpResponseMessage r)
    {
        var json = await r.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json).RootElement.Clone();
    }
}
