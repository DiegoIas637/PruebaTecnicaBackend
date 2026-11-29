using System.Net;
using System.Text.Json;

namespace Application.Tests.Integration;

public class TripR07ScenarioTests : IntegrationTest
{
    private async Task<HttpResponseMessage> Register(string tank, string height, string temperature, string antibiotic, string end, string recorded)
    {
        var http = await ApiHost.ClientFor(DevUser.CollectorR07);
        return await http.PostAsync(CollectionsPath, Api.Json(Api.Body(tank, height, temperature, antibiotic, end, recorded)));
    }

    private async Task<JsonElement> Load(string? trip = null)
    {
        var http = await ApiHost.ClientFor(DevUser.CollectorR07);
        var response = await http.GetAsync(Api.CollectionsPath(trip ?? Trip));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Api.Read(response)).GetProperty("carga");
    }

    [Fact]
    public async Task The_seed_script_loads_the_five_previous_collections_with_5700_liters()
    {
        var load = await Load(Api.SeededTrip);

        Assert.Equal("V-R07-1119", load.GetProperty("viaje").GetString());
        Assert.Equal("TTR-412", load.GetProperty("placa").GetString());
        Assert.Equal(5700, load.GetProperty("litros").GetInt64());
        Assert.Equal(5882.4m, load.GetProperty("kg").GetDecimal());
        Assert.Equal(6000, load.GetProperty("capacidad_l").GetInt32());
        Assert.Equal(6150m, load.GetProperty("carga_util_kg").GetDecimal());
        Assert.Equal(259, load.GetProperty("restante_l").GetInt32());
        Assert.Equal(267.6m, load.GetProperty("restante_kg").GetDecimal());
    }

    [Fact]
    public async Task The_seven_measurements_in_order()
    {
        var r1 = await Register("T-0412", "20.9", "3.8", "NEGATIVO", "07:02", "07:09");
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        var m1 = await Api.Read(r1);
        Assert.Equal(Trip, m1.GetProperty("viaje").GetString());
        Assert.Equal("RECOLECTADA", m1.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.Null, m1.GetProperty("motivo").ValueKind);
        Assert.Equal(161, m1.GetProperty("litros").GetInt32());
        Assert.Equal(166.2m, m1.GetProperty("kg").GetDecimal());
        Assert.Equal(355_810, m1.GetProperty("valor_cop").GetInt64());
        Assert.Equal("Finca El Mortiño", m1.GetProperty("finca").GetString());
        Assert.Equal("XXXX6231", m1.GetProperty("ganadero").GetProperty("cedula_enmascarada").GetString());
        Assert.Equal("2026-11-19T09:40:00-05:00", m1.GetProperty("recibida_en").GetString());
        Assert.Equal("2026-11-19T07:02:00-05:00", m1.GetProperty("medicion_fin").GetString());

        var l1 = await Load();
        Assert.Equal(5861, l1.GetProperty("litros").GetInt64());
        Assert.Equal(6048.6m, l1.GetProperty("kg").GetDecimal());
        Assert.Equal(98, l1.GetProperty("restante_l").GetInt32());
        Assert.Equal(101.4m, l1.GetProperty("restante_kg").GetDecimal());

        var r2 = await Register("T-0377", "15.0", "3.9", "NEGATIVO", "07:25", "07:31");
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
        var m2 = await Api.Read(r2);
        Assert.Equal("NO_CABE", m2.GetProperty("motivo").GetString());
        Assert.Equal(98, m2.GetProperty("restante_l").GetInt32());

        var r3 = await Register("T-0412", "15.0", "4.0", "NEGATIVO", "07:50", "07:57");
        Assert.Equal(HttpStatusCode.Created, r3.StatusCode);
        var m3 = await Api.Read(r3);
        Assert.Equal(98, m3.GetProperty("litros").GetInt32());
        Assert.Equal(101.1m, m3.GetProperty("kg").GetDecimal());
        Assert.Equal(216_580, m3.GetProperty("valor_cop").GetInt64());

        var l3 = await Load();
        Assert.Equal(5959, l3.GetProperty("litros").GetInt64());
        Assert.Equal(6149.7m, l3.GetProperty("kg").GetDecimal());
        Assert.Equal(0, l3.GetProperty("restante_l").GetInt32());
        Assert.Equal(0.3m, l3.GetProperty("restante_kg").GetDecimal());

        var r4 = await Register("T-0215", "45.0", "6.4", "NEGATIVO", "08:10", "08:14");
        Assert.Equal(HttpStatusCode.Created, r4.StatusCode);
        var m4 = await Api.Read(r4);
        Assert.Equal("NO_RECOLECTADA", m4.GetProperty("estado").GetString());
        Assert.Equal("TEMPERATURA", m4.GetProperty("motivo").GetString());
        Assert.Equal(0, m4.GetProperty("litros").GetInt32());
        Assert.Equal(0m, m4.GetProperty("kg").GetDecimal());
        Assert.Equal(0, m4.GetProperty("valor_cop").GetInt64());

        var r5 = await Register("T-0377", "45.0", "3.7", "POSITIVO", "08:30", "08:35");
        Assert.Equal(HttpStatusCode.Created, r5.StatusCode);
        Assert.Equal("ANTIBIOTICO", (await Api.Read(r5)).GetProperty("motivo").GetString());

        var r6 = await Register("T-0412", "12.0", "3.5", "NEGATIVO", "08:50", "08:52");
        Assert.Equal(HttpStatusCode.Created, r6.StatusCode);
        Assert.Equal("ALTURA_MINIMA", (await Api.Read(r6)).GetProperty("motivo").GetString());

        var r7 = await Register("T-0215", "55.0", "4.2", "NEGATIVO", "09:10", "09:35");
        Assert.Equal(HttpStatusCode.BadRequest, r7.StatusCode);
        var e7 = (await Api.Read(r7)).GetProperty("errores");
        Assert.Equal("medicion_fin", e7[0].GetProperty("campo").GetString());

        var http = await ApiHost.ClientFor(DevUser.CollectorR07);
        var all = await Api.Read(await http.GetAsync(CollectionsPath));
        Assert.Equal(10, all.GetProperty("total").GetInt32());
        Assert.Equal(1, all.GetProperty("pagina").GetInt32());
        Assert.Equal(50, all.GetProperty("tamano").GetInt32());
        Assert.Equal("2026-11-19T09:40:00-05:00", all.GetProperty("calculado_en").GetString());
        Assert.Equal(10, all.GetProperty("items").GetArrayLength());

        var notCollected = await Api.Read(await http.GetAsync(CollectionsPath + "?estado=NO_RECOLECTADA&pagina=1&tamano=50"));
        Assert.Equal(3, notCollected.GetProperty("total").GetInt32());
        Assert.All(notCollected.GetProperty("items").EnumerateArray(), i => Assert.Equal("NO_RECOLECTADA", i.GetProperty("estado").GetString()));

        var collected = await Api.Read(await http.GetAsync(CollectionsPath + "?estado=RECOLECTADA"));
        Assert.Equal(7, collected.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task An_identical_retry_returns_the_same_collection_and_does_not_double_the_load()
    {
        var http = await ApiHost.ClientFor(DevUser.CollectorR07);
        var body = Api.Body("T-0412", "20.9", "3.8", "NEGATIVO", "07:02", "07:09");

        var first = await http.PostAsync(CollectionsPath, Api.Json(body));
        var second = await http.PostAsync(CollectionsPath, Api.Json(body));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.True(second.Headers.Contains("Idempotent-Replay"));
        Assert.Equal((await Api.Read(first)).GetProperty("id").GetString(), (await Api.Read(second)).GetProperty("id").GetString());
        Assert.Equal(5861, (await Load()).GetProperty("litros").GetInt64());
    }

    [Fact]
    public async Task Twenty_concurrent_requests_never_exceed_the_payload()
    {
        var http = await ApiHost.ClientFor(DevUser.CollectorR07);
        var requests = Enumerable.Range(0, 20).Select(i =>
            http.PostAsync(CollectionsPath, Api.Json(Api.Body("T-0412", "15.0", "4.5", "NEGATIVO", $"09:{20 + i}", "09:39"))));

        var responses = await Task.WhenAll(requests);

        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(18, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var load = await Load();
        Assert.Equal(5700 + 196, load.GetProperty("litros").GetInt64());
        Assert.True(load.GetProperty("kg").GetDecimal() <= load.GetProperty("carga_util_kg").GetDecimal());
    }
}
