using System.Collections.Concurrent;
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

namespace Application.Tests.Integration;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);
    public static readonly DateTimeOffset QueryTime = new(2026, 11, 19, 9, 40, 0, Colombia);

    private static readonly ConcurrentDictionary<string, Lazy<Task<string>>> Tokens = new();

    public FakeTimeProvider Clock { get; } = new(QueryTime);

    public Dictionary<string, string?> Settings { get; } = new();

    public string EnvironmentName { get; init; } = "Development";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = TestDatabase.ConnectionString,
            });
            cfg.AddInMemoryCollection(Settings);
        });
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(Clock);
        });
    }

    public HttpClient Anonymous() => CreateClient();

    public async Task<HttpClient> ClientFor(DevUser user)
    {
        var token = await Tokens.GetOrAdd(user.Username, _ => new Lazy<Task<string>>(() => LoginAsync(user))).Value;
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task<HttpResponseMessage> PostLoginAsync(string? username, string? password) =>
        await CreateClient().PostAsJsonAsync("/api/v1/sesiones", new { usuario = username, contrasena = password });

    private async Task<string> LoginAsync(DevUser user)
    {
        var response = await PostLoginAsync(user.Username, user.Password);
        response.EnsureSuccessStatusCode();
        return (await Api.Read(response)).GetProperty("token").GetString()!;
    }
}

public sealed record DevUser(string Username, string Password)
{
    public static readonly DevUser CollectorR07 = new("recolector.r07", "Recolector.R07!");
    public static readonly DevUser CoordinatorR07 = new("coordinador.r07", "Coordinador.R07!");
    public static readonly DevUser CollectorR03 = new("recolector.r03", "Recolector.R03!");
}

public static class Api
{
    public const string SeededTrip = "V-R07-1119";

    public static string CollectionsPath(string trip) => $"/api/v1/viajes/{trip}/recolecciones";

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

public abstract class IntegrationTest : IAsyncLifetime
{
    protected ApiFactory ApiHost { get; private set; } = null!;

    protected string Trip { get; private set; } = "";

    protected virtual ApiFactory CreateFactory() => new();

    public async Task InitializeAsync()
    {
        await TestDatabase.EnsureCreatedAsync();
        Trip = await TestDatabase.CloneDemoTripAsync();
        ApiHost = CreateFactory();
    }

    public async Task DisposeAsync() => await ApiHost.DisposeAsync();

    protected string CollectionsPath => Api.CollectionsPath(Trip);
}
