using System.Net;
using System.Text.Json;

namespace PruebaTecnicaBackend.Tests;

/// <summary>
/// Las 5 recolecciones previas y las 7 mediciones del enunciado (4.1), en orden, sobre el viaje V-R07-1119
/// consultado el 2026-11-19 a las 09:40. Es un solo escenario con estado: cada paso depende del anterior.
/// </summary>
public class EscenarioViajeR07Tests : IDisposable
{
    private readonly ApiFactory _api = new();
    private readonly HttpClient _http;

    public EscenarioViajeR07Tests() => _http = _api.Recolector();

    public void Dispose() { _http.Dispose(); _api.Dispose(); }

    private async Task<HttpResponseMessage> Registrar(string tanque, string altura, string temp, string antibiotico, string fin, string registrada) =>
        await _http.PostAsync(Api.RutaRecolecciones(), Api.Json(Api.Cuerpo(tanque, altura, temp, antibiotico, fin, registrada)));

    private async Task<JsonElement> Carga()
    {
        var r = await _http.GetAsync(Api.RutaRecolecciones());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await Api.Leer(r)).GetProperty("carga");
    }

    [Fact]
    public async Task Las_cinco_recolecciones_previas_suman_5700_L_antes_de_la_primera_medicion()
    {
        var carga = await Carga();

        Assert.Equal("V-R07-1119", carga.GetProperty("viaje").GetString());
        Assert.Equal("TTR-412", carga.GetProperty("placa").GetString());
        Assert.Equal(5700, carga.GetProperty("litros").GetInt64());
        Assert.Equal(5882.4m, carga.GetProperty("kg").GetDecimal());
        Assert.Equal(6000, carga.GetProperty("capacidad_l").GetInt32());
        Assert.Equal(6150m, carga.GetProperty("carga_util_kg").GetDecimal());
        Assert.Equal(259, carga.GetProperty("restante_l").GetInt32()); // el peso limita antes que los 300 L de capacidad
        Assert.Equal(267.6m, carga.GetProperty("restante_kg").GetDecimal());
    }

    [Fact]
    public async Task Las_siete_mediciones_en_orden()
    {
        // 1. T-0412, 20.9 cm → 161 L, entra
        var r1 = await Registrar("T-0412", "20.9", "3.8", "NEGATIVO", "07:02", "07:09");
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        var m1 = await Api.Leer(r1);
        Assert.Equal("RECOLECTADA", m1.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.Null, m1.GetProperty("motivo").ValueKind);
        Assert.Equal(161, m1.GetProperty("litros").GetInt32());
        Assert.Equal(166.2m, m1.GetProperty("kg").GetDecimal());
        Assert.Equal(355_810, m1.GetProperty("valor_cop").GetInt64());
        Assert.Equal("Finca El Mortiño", m1.GetProperty("finca").GetString());
        Assert.Equal("XXXX6231", m1.GetProperty("ganadero").GetProperty("cedula_enmascarada").GetString());
        Assert.Equal("2026-11-19T09:40:00-05:00", m1.GetProperty("recibida_en").GetString());
        Assert.Equal("2026-11-19T07:02:00-05:00", m1.GetProperty("medicion_fin").GetString());

        var c1 = await Carga();
        Assert.Equal(5861, c1.GetProperty("litros").GetInt64());
        Assert.Equal(6048.6m, c1.GetProperty("kg").GetDecimal());
        Assert.Equal(98, c1.GetProperty("restante_l").GetInt32());
        Assert.Equal(101.4m, c1.GetProperty("restante_kg").GetDecimal());

        // 2. T-0377, 15.0 cm → 125 L, no cabe (restan 98)
        var r2 = await Registrar("T-0377", "15.0", "3.9", "NEGATIVO", "07:25", "07:31");
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
        var m2 = await Api.Leer(r2);
        Assert.Equal("NO_CABE", m2.GetProperty("motivo").GetString());
        Assert.Equal(98, m2.GetProperty("restante_l").GetInt32());

        // 3. T-0412, 15.0 cm → 98 L, cabe justo y deja la carga útil casi en el tope
        var r3 = await Registrar("T-0412", "15.0", "4.0", "NEGATIVO", "07:50", "07:57");
        Assert.Equal(HttpStatusCode.Created, r3.StatusCode);
        var m3 = await Api.Leer(r3);
        Assert.Equal(98, m3.GetProperty("litros").GetInt32());
        Assert.Equal(101.1m, m3.GetProperty("kg").GetDecimal());
        Assert.Equal(216_580, m3.GetProperty("valor_cop").GetInt64()); // 4.0 °C todavía recibe bonificación

        var c3 = await Carga();
        Assert.Equal(5959, c3.GetProperty("litros").GetInt64());
        Assert.Equal(6149.7m, c3.GetProperty("kg").GetDecimal());
        Assert.Equal(0, c3.GetProperty("restante_l").GetInt32());
        Assert.Equal(0.3m, c3.GetProperty("restante_kg").GetDecimal());

        // 4. T-0215, 6.4 °C → no recolectada por temperatura (no se verifica si cabe)
        var r4 = await Registrar("T-0215", "45.0", "6.4", "NEGATIVO", "08:10", "08:14");
        Assert.Equal(HttpStatusCode.Created, r4.StatusCode);
        var m4 = await Api.Leer(r4);
        Assert.Equal("NO_RECOLECTADA", m4.GetProperty("estado").GetString());
        Assert.Equal("TEMPERATURA", m4.GetProperty("motivo").GetString());
        Assert.Equal(0, m4.GetProperty("litros").GetInt32());
        Assert.Equal(0m, m4.GetProperty("kg").GetDecimal());
        Assert.Equal(0, m4.GetProperty("valor_cop").GetInt64());

        // 5. T-0377, antibióticos POSITIVO
        var r5 = await Registrar("T-0377", "45.0", "3.7", "POSITIVO", "08:30", "08:35");
        Assert.Equal(HttpStatusCode.Created, r5.StatusCode);
        Assert.Equal("ANTIBIOTICO", (await Api.Leer(r5)).GetProperty("motivo").GetString());

        // 6. T-0412, 12.0 cm → bajo el agitador
        var r6 = await Registrar("T-0412", "12.0", "3.5", "NEGATIVO", "08:50", "08:52");
        Assert.Equal(HttpStatusCode.Created, r6.StatusCode);
        Assert.Equal("ALTURA_MINIMA", (await Api.Leer(r6)).GetProperty("motivo").GetString());

        // 7. T-0215, medición terminada a las 09:10 y confirmada a las 09:35: 25 min > 20 → medir de nuevo
        var r7 = await Registrar("T-0215", "55.0", "4.2", "NEGATIVO", "09:10", "09:35");
        Assert.Equal(HttpStatusCode.BadRequest, r7.StatusCode);
        var e7 = (await Api.Leer(r7)).GetProperty("errores");
        Assert.Equal("medicion_fin", e7[0].GetProperty("campo").GetString());

        // Estado final consultado a las 09:40: 5 previas + 5 aceptadas (1, 3, 4, 5, 6). La 2 y la 7 no se guardaron.
        var lista = await Api.Leer(await _http.GetAsync(Api.RutaRecolecciones()));
        Assert.Equal(10, lista.GetProperty("total").GetInt32());
        Assert.Equal(1, lista.GetProperty("pagina").GetInt32());
        Assert.Equal(50, lista.GetProperty("tamano").GetInt32());
        Assert.Equal("2026-11-19T09:40:00-05:00", lista.GetProperty("calculado_en").GetString());
        Assert.Equal(10, lista.GetProperty("items").GetArrayLength());

        var no = await Api.Leer(await _http.GetAsync(Api.RutaRecolecciones() + "?estado=NO_RECOLECTADA&pagina=1&tamano=50"));
        Assert.Equal(3, no.GetProperty("total").GetInt32());
        Assert.All(no.GetProperty("items").EnumerateArray(), i => Assert.Equal("NO_RECOLECTADA", i.GetProperty("estado").GetString()));

        var si = await Api.Leer(await _http.GetAsync(Api.RutaRecolecciones() + "?estado=RECOLECTADA"));
        Assert.Equal(7, si.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Un_reintento_identico_devuelve_la_misma_recoleccion_y_no_suma_la_carga_dos_veces()
    {
        var cuerpo = Api.Cuerpo("T-0412", "20.9", "3.8", "NEGATIVO", "07:02", "07:09");

        var primera = await _http.PostAsync(Api.RutaRecolecciones(), Api.Json(cuerpo));
        var segunda = await _http.PostAsync(Api.RutaRecolecciones(), Api.Json(cuerpo));

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        Assert.Equal(HttpStatusCode.Created, segunda.StatusCode);
        Assert.True(segunda.Headers.Contains("Idempotent-Replay"));
        Assert.Equal((await Api.Leer(primera)).GetProperty("id").GetString(), (await Api.Leer(segunda)).GetProperty("id").GetString());
        Assert.Equal(5861, (await Carga()).GetProperty("litros").GetInt64());
    }

    [Fact]
    public async Task Veinte_envios_simultaneos_nunca_superan_la_carga_util()
    {
        // Cada envío es de 98 L (T-0412 a 15 cm). Con 259 L de saldo caben exactamente 2.
        var envios = Enumerable.Range(0, 20).Select(i =>
            _http.PostAsync(Api.RutaRecolecciones(),
                Api.Json(Api.Cuerpo("T-0412", "15.0", "4.5", "NEGATIVO", $"09:{20 + i}", "09:39"))));

        var respuestas = await Task.WhenAll(envios);

        Assert.Equal(2, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(18, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var carga = await Carga();
        Assert.Equal(5700 + 196, carga.GetProperty("litros").GetInt64());
        Assert.True(carga.GetProperty("kg").GetDecimal() <= carga.GetProperty("carga_util_kg").GetDecimal());
    }
}
