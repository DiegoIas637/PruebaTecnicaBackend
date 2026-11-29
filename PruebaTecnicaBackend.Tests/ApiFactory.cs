using System.Net.Http.Headers;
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

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);

    private readonly string _databaseFile = Path.Combine(Path.GetTempPath(), $"collections-{Guid.NewGuid():N}.db");

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 11, 19, 9, 40, 0, Colombia));

    public Dictionary<string, string?> Settings { get; } = new();

    public string EnvironmentName { get; init; } = "Development";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Main"] = $"Data Source={_databaseFile};Default Timeout=30",
            });
            cfg.AddInMemoryCollection(Settings);
        });
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(Clock);
        });
    }

    public HttpClient Client(string? token)
    {
        var client = CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public HttpClient Collector() => Client(Tokens.CollectorR07);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        foreach (var file in new[] { _databaseFile, _databaseFile + "-wal", _databaseFile + "-shm" })
        {
            try { File.Delete(file); } catch (IOException) { }
        }
    }
}

public static class Tokens
{
    public const string CollectorR07 = "dev-recolector-r07";
    public const string CoordinatorR07 = "dev-coordinador-r07";
    public const string CollectorR03 = "dev-recolector-r03";
}

public static class Api
{
    public const string Trip = "V-R07-1119";

    public static string CollectionsPath(string trip = Trip) => $"/api/v1/viajes/{trip}/recolecciones";

    public static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    public static string Body(string tank, string height, string temperature, string antibiotic, string end, string recorded) => $$"""
        {
          "tanque": "{{tank}}",
          "altura_cm": {{height}},
          "temperatura_c": {{temperature}},
          "antibiotico": "{{antibiotic}}",
          "medicion_fin": "2026-11-19T{{end}}:00-05:00",
          "registrada_en": "2026-11-19T{{recorded}}:00-05:00"
        }
        """;

    public static async Task<JsonElement> Read(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json).RootElement.Clone();
    }
}
