using System.Net;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PruebaTecnicaBackend.Adapters.Outbound.Persistence;

namespace PruebaTecnicaBackend.Tests;

public class AccessTests : IDisposable
{
    private readonly ApiFactory _api = new();
    public void Dispose() => _api.Dispose();

    private static string ValidBody => Api.Body("T-0412", "15.0", "4.5", "NEGATIVO", "09:30", "09:35");

    [Fact]
    public async Task Missing_or_invalid_token_returns_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Client(null).GetAsync(Api.CollectionsPath())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Client("does-not-exist").GetAsync(Api.CollectionsPath())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Client(null).PostAsync(Api.CollectionsPath(), Api.Json(ValidBody))).StatusCode);
    }

    [Fact]
    public async Task Only_the_collector_registers_and_the_coordinator_only_reads()
    {
        var coordinator = _api.Client(Tokens.CoordinatorR07);

        Assert.Equal(HttpStatusCode.Forbidden, (await coordinator.PostAsync(Api.CollectionsPath(), Api.Json(ValidBody))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await coordinator.GetAsync(Api.CollectionsPath())).StatusCode);
    }

    [Fact]
    public async Task A_user_from_another_route_sees_the_trip_as_missing()
    {
        var otherRoute = _api.Client(Tokens.CollectorR03);

        Assert.Equal(HttpStatusCode.NotFound, (await otherRoute.GetAsync(Api.CollectionsPath())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherRoute.PostAsync(Api.CollectionsPath(), Api.Json(ValidBody))).StatusCode);
    }

    [Fact]
    public async Task Unknown_trip_or_tank_returns_404()
    {
        var http = _api.Collector();

        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(Api.CollectionsPath("V-R07-0000"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await http.PostAsync(Api.CollectionsPath("V-R07-0000"), Api.Json(ValidBody))).StatusCode);
        var tankFromOtherRoute = Api.Body("T-0901", "45.0", "4.5", "NEGATIVO", "09:30", "09:35");
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync(Api.CollectionsPath(), Api.Json(tankFromOtherRoute))).StatusCode);
    }

    [Fact]
    public async Task Api_responses_are_not_cached_and_never_expose_the_full_farmer_id()
    {
        var http = _api.Collector();
        var response = await http.GetAsync(Api.CollectionsPath());
        var text = await response.Content.ReadAsStringAsync();

        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        Assert.Contains("nosniff", response.Headers.GetValues("X-Content-Type-Options"));
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
        Assert.DoesNotContain("cedula\"", text);
        Assert.DoesNotContain("1000010", text);
        Assert.Matches("XXXX0101", text);
    }

    [Fact]
    public async Task Collections_cannot_be_modified_or_deleted_even_with_raw_sql()
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var update = await Assert.ThrowsAsync<SqliteException>(() =>
            db.Database.ExecuteSqlRawAsync("UPDATE collections SET Liters = 1"));
        var delete = await Assert.ThrowsAsync<SqliteException>(() =>
            db.Database.ExecuteSqlRawAsync("DELETE FROM collections"));
        Assert.Contains("immutable", update.Message);
        Assert.Contains("immutable", delete.Message);

        var any = await db.Collections.FirstAsync();
        db.Remove(any);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
}

public class ValidationTests : IDisposable
{
    private readonly ApiFactory _api = new();
    private readonly HttpClient _http;

    public ValidationTests() => _http = _api.Collector();
    public void Dispose() => _api.Dispose();

    private async Task<HttpResponseMessage> Send(string json) => await _http.PostAsync(Api.CollectionsPath(), Api.Json(json));

    private static string Body(
        string tank = "\"T-0412\"", string height = "15.0", string temperature = "4.5", string antibiotic = "\"NEGATIVO\"",
        string end = "\"2026-11-19T09:30:00-05:00\"", string recorded = "\"2026-11-19T09:35:00-05:00\"") => $$"""
        { "tanque": {{tank}}, "altura_cm": {{height}}, "temperatura_c": {{temperature}}, "antibiotico": {{antibiotic}},
          "medicion_fin": {{end}}, "registrada_en": {{recorded}} }
        """;

    private async Task AssertFieldError(string json, string field)
    {
        var response = await Send(json);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await Api.Read(response)).GetProperty("errores").EnumerateArray().ToList();
        Assert.Contains(errors, e => e.GetProperty("campo").GetString() == field && !string.IsNullOrWhiteSpace(e.GetProperty("mensaje").GetString()));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3.5")]
    [InlineData("20.95")]
    [InlineData("105.1")]
    [InlineData("\"20.9\"")]
    [InlineData("null")]
    public async Task Invalid_height(string height) => await AssertFieldError(Body(height: height), "altura_cm");

    [Theory]
    [InlineData("-5.1")]
    [InlineData("40.1")]
    [InlineData("4.55")]
    [InlineData("null")]
    public async Task Invalid_temperature(string temperature) => await AssertFieldError(Body(temperature: temperature), "temperatura_c");

    [Theory]
    [InlineData("\"TAL_VEZ\"")]
    [InlineData("\"Negative\"")]
    [InlineData("1")]
    [InlineData("null")]
    public async Task Invalid_antibiotic(string antibiotic) => await AssertFieldError(Body(antibiotic: antibiotic), "antibiotico");

    [Theory]
    [InlineData("\"\"")]
    [InlineData("null")]
    public async Task Tank_is_required(string tank) => await AssertFieldError(Body(tank: tank), "tanque");

    [Theory]
    [InlineData("\"2026-11-19T09:41:00-05:00\"")]
    [InlineData("\"2026-11-19T09:30:00\"")]
    [InlineData("\"ayer\"")]
    [InlineData("null")]
    public async Task Invalid_measurement_end(string end) => await AssertFieldError(Body(end: end), "medicion_fin");

    [Fact]
    public async Task Future_recorded_at_is_invalid() =>
        await AssertFieldError(Body(recorded: "\"2026-11-19T09:40:01-05:00\""), "registrada_en");

    [Fact]
    public async Task Measurement_ending_after_recording_is_invalid() =>
        await AssertFieldError(Body(end: "\"2026-11-19T09:36:00-05:00\""), "medicion_fin");

    [Theory]
    [InlineData("2026-11-19T07:00:00-05:00", "2026-11-19T07:20:00-05:00", HttpStatusCode.Created)]
    [InlineData("2026-11-19T07:00:00-05:00", "2026-11-19T07:20:01-05:00", HttpStatusCode.BadRequest)]
    [InlineData("2026-11-19T12:00:00+00:00", "2026-11-19T12:19:00+00:00", HttpStatusCode.Created)]
    public async Task Measurement_is_valid_for_20_minutes(string end, string recorded, HttpStatusCode expected)
    {
        var response = await Send(Body(end: $"\"{end}\"", recorded: $"\"{recorded}\""));
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task A_late_offline_submission_is_accepted_if_the_measurement_was_valid_when_confirmed()
    {
        var response = await Send(Body(end: "\"2026-11-19T07:02:00-05:00\"", recorded: "\"2026-11-19T07:09:00-05:00\""));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task All_errors_are_returned_together()
    {
        var response = await Send("""{ "tanque": "T-0412", "altura_cm": 0 }""");
        var fields = (await Api.Read(response)).GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("altura_cm", fields);
        Assert.Contains("temperatura_c", fields);
        Assert.Contains("antibiotico", fields);
        Assert.Contains("medicion_fin", fields);
        Assert.Contains("registrada_en", fields);
    }

    [Fact]
    public async Task Malformed_json_returns_400_with_the_errors_format()
    {
        var response = await Send("{ esto no es json");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await Api.Read(response)).TryGetProperty("errores", out _));
    }

    [Fact]
    public async Task Error_messages_are_in_spanish()
    {
        var response = await Send(Body(height: "0"));
        var message = (await Api.Read(response)).GetProperty("errores")[0].GetProperty("mensaje").GetString();
        Assert.Equal("La altura debe ser mayor que 0.", message);
    }

    [Fact]
    public async Task Maximum_tank_height_is_valid_and_evaluated_against_the_calibration()
    {
        var response = await Send(Body(height: "105.0"));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(259, (await Api.Read(response)).GetProperty("restante_l").GetInt32());
    }

    [Fact]
    public async Task A_rejected_collection_uses_no_capacity_and_is_never_rejected_for_not_fitting()
    {
        var response = await Send(Body(height: "105.0", antibiotic: "\"POSITIVO\""));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("ANTIBIOTICO", (await Api.Read(response)).GetProperty("motivo").GetString());
    }

    [Fact]
    public async Task Clock_tolerance_is_configurable()
    {
        using var api = new ApiFactory { Settings = { ["BusinessRules:ClockToleranceSeconds"] = "120" } };
        var response = await api.Collector().PostAsync(Api.CollectionsPath(),
            Api.Json(Body(end: "\"2026-11-19T09:40:30-05:00\"", recorded: "\"2026-11-19T09:41:00-05:00\"")));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}

public class ListingTests : IDisposable
{
    private readonly ApiFactory _api = new();
    private readonly HttpClient _http;

    public ListingTests() => _http = _api.Collector();
    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Pages_are_sorted_newest_first_and_report_the_total()
    {
        var p1 = await Api.Read(await _http.GetAsync(Api.CollectionsPath() + "?pagina=1&tamano=2"));
        var p3 = await Api.Read(await _http.GetAsync(Api.CollectionsPath() + "?pagina=3&tamano=2"));
        var p4 = await Api.Read(await _http.GetAsync(Api.CollectionsPath() + "?pagina=4&tamano=2"));

        Assert.Equal(5, p1.GetProperty("total").GetInt32());
        Assert.Equal(["T-0130", "T-0122"], p1.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("tanque").GetString()!).ToArray());
        Assert.Equal(["T-0101"], p3.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("tanque").GetString()!).ToArray());
        Assert.Equal(0, p4.GetProperty("items").GetArrayLength());
        Assert.Equal(259, p1.GetProperty("carga").GetProperty("restante_l").GetInt32());
    }

    [Theory]
    [InlineData("?tamano=51")]
    [InlineData("?tamano=0")]
    [InlineData("?pagina=0")]
    [InlineData("?pagina=abc")]
    [InlineData("?estado=OTRO")]
    [InlineData("?estado=Collected")]
    public async Task Invalid_parameters_return_400_with_errors(string query)
    {
        var response = await _http.GetAsync(Api.CollectionsPath() + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await Api.Read(response)).TryGetProperty("errores", out _));
    }
}
