using System.Net;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PruebaTecnicaBackend.Infrastructure;

namespace PruebaTecnicaBackend.Tests;

public class AccesoTests : IDisposable
{
    private readonly ApiFactory _api = new();
    public void Dispose() => _api.Dispose();

    private static string Valido => Api.Cuerpo("T-0412", "15.0", "4.5", "NEGATIVO", "09:30", "09:35");

    [Fact]
    public async Task Sin_token_o_con_token_invalido_responde_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Cliente(null).GetAsync(Api.RutaRecolecciones())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Cliente("no-existe").GetAsync(Api.RutaRecolecciones())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Cliente(null).PostAsync(Api.RutaRecolecciones(), Api.Json(Valido))).StatusCode);
    }

    [Fact]
    public async Task Solo_el_recolector_registra_el_coordinador_solo_consulta()
    {
        var coordinador = _api.Cliente(Tokens.CoordinadorR07);

        Assert.Equal(HttpStatusCode.Forbidden, (await coordinador.PostAsync(Api.RutaRecolecciones(), Api.Json(Valido))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await coordinador.GetAsync(Api.RutaRecolecciones())).StatusCode);
    }

    [Fact]
    public async Task Un_usuario_de_otra_ruta_ve_el_viaje_como_inexistente()
    {
        var otraRuta = _api.Cliente(Tokens.RecolectorR03);

        Assert.Equal(HttpStatusCode.NotFound, (await otraRuta.GetAsync(Api.RutaRecolecciones())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otraRuta.PostAsync(Api.RutaRecolecciones(), Api.Json(Valido))).StatusCode);
    }

    [Fact]
    public async Task Viaje_o_tanque_inexistente_responde_404()
    {
        var http = _api.Recolector();

        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(Api.RutaRecolecciones("V-R07-0000"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await http.PostAsync(Api.RutaRecolecciones("V-R07-0000"), Api.Json(Valido))).StatusCode);
        // T-0901 existe, pero en la ruta R03
        var otroTanque = Api.Cuerpo("T-0901", "45.0", "4.5", "NEGATIVO", "09:30", "09:35");
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync(Api.RutaRecolecciones(), Api.Json(otroTanque))).StatusCode);
    }

    [Fact]
    public async Task Las_respuestas_de_la_API_no_se_cachean_ni_exponen_la_cedula_completa()
    {
        var http = _api.Recolector();
        var respuesta = await http.GetAsync(Api.RutaRecolecciones());
        var texto = await respuesta.Content.ReadAsStringAsync();

        Assert.Contains("no-store", respuesta.Headers.CacheControl?.ToString());
        Assert.Contains("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options"));
        Assert.True(respuesta.Headers.Contains("Content-Security-Policy"));
        Assert.DoesNotContain("cedula\"", texto);          // el campo plano no existe: solo cedula_enmascarada
        Assert.DoesNotContain("1000010", texto);           // ninguna cédula completa del catálogo
        Assert.Matches("XXXX0101", texto);
    }

    [Fact]
    public async Task Las_recolecciones_no_se_pueden_modificar_ni_borrar_ni_con_sql_directo()
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var update = await Assert.ThrowsAsync<SqliteException>(() =>
            db.Database.ExecuteSqlRawAsync("UPDATE recolecciones SET Litros = 1"));
        var delete = await Assert.ThrowsAsync<SqliteException>(() =>
            db.Database.ExecuteSqlRawAsync("DELETE FROM recolecciones"));
        Assert.Contains("inmutables", update.Message);
        Assert.Contains("inmutables", delete.Message);

        var una = await db.Recolecciones.FirstAsync();
        db.Remove(una);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
}

public class ValidacionTests : IDisposable
{
    private readonly ApiFactory _api = new();
    private readonly HttpClient _http;

    public ValidacionTests() => _http = _api.Recolector();
    public void Dispose() => _api.Dispose();

    private async Task<HttpResponseMessage> Enviar(string json) => await _http.PostAsync(Api.RutaRecolecciones(), Api.Json(json));

    private static string Cuerpo(
        string tanque = "\"T-0412\"", string altura = "15.0", string temperatura = "4.5", string antibiotico = "\"NEGATIVO\"",
        string fin = "\"2026-11-19T09:30:00-05:00\"", string registrada = "\"2026-11-19T09:35:00-05:00\"") => $$"""
        { "tanque": {{tanque}}, "altura_cm": {{altura}}, "temperatura_c": {{temperatura}}, "antibiotico": {{antibiotico}},
          "medicion_fin": {{fin}}, "registrada_en": {{registrada}} }
        """;

    private async Task AssertCampo(string json, string campo)
    {
        var r = await Enviar(json);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var errores = (await Api.Leer(r)).GetProperty("errores").EnumerateArray().ToList();
        Assert.Contains(errores, e => e.GetProperty("campo").GetString() == campo && !string.IsNullOrWhiteSpace(e.GetProperty("mensaje").GetString()));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3.5")]
    [InlineData("20.95")]       // dos decimales
    [InlineData("105.1")]       // por encima de la última fila de T-0412
    [InlineData("\"20.9\"")]    // texto en lugar de número
    [InlineData("null")]
    public async Task Altura_invalida(string altura) => await AssertCampo(Cuerpo(altura: altura), "altura_cm");

    [Theory]
    [InlineData("-5.1")]
    [InlineData("40.1")]
    [InlineData("4.55")]
    [InlineData("null")]
    public async Task Temperatura_invalida(string temperatura) => await AssertCampo(Cuerpo(temperatura: temperatura), "temperatura_c");

    [Theory]
    [InlineData("\"TAL_VEZ\"")]
    [InlineData("1")]
    [InlineData("null")]
    public async Task Antibiotico_invalido(string antibiotico) => await AssertCampo(Cuerpo(antibiotico: antibiotico), "antibiotico");

    [Theory]
    [InlineData("\"\"")]
    [InlineData("null")]
    public async Task Tanque_obligatorio(string tanque) => await AssertCampo(Cuerpo(tanque: tanque), "tanque");

    [Theory]
    [InlineData("\"2026-11-19T09:41:00-05:00\"")]   // un minuto en el futuro
    [InlineData("\"2026-11-19T09:30:00\"")]         // sin desfase
    [InlineData("\"ayer\"")]
    [InlineData("null")]
    public async Task Fin_de_medicion_invalido(string fin) => await AssertCampo(Cuerpo(fin: fin), "medicion_fin");

    [Fact]
    public async Task Hora_de_registro_futura_es_invalida() =>
        await AssertCampo(Cuerpo(registrada: "\"2026-11-19T09:40:01-05:00\""), "registrada_en");

    [Fact]
    public async Task Medicion_posterior_al_registro_es_invalida() =>
        await AssertCampo(Cuerpo(fin: "\"2026-11-19T09:36:00-05:00\""), "medicion_fin");

    [Theory]
    [InlineData("2026-11-19T07:00:00-05:00", "2026-11-19T07:20:00-05:00", HttpStatusCode.Created)]   // exactamente 20:00
    [InlineData("2026-11-19T07:00:00-05:00", "2026-11-19T07:20:01-05:00", HttpStatusCode.BadRequest)] // 20:01
    [InlineData("2026-11-19T12:00:00+00:00", "2026-11-19T12:19:00+00:00", HttpStatusCode.Created)]    // mismo instante en otro desfase
    public async Task Vigencia_de_la_medicion_de_20_minutos(string fin, string registrada, HttpStatusCode esperado)
    {
        var r = await Enviar(Cuerpo(fin: $"\"{fin}\"", registrada: $"\"{registrada}\""));
        Assert.Equal(esperado, r.StatusCode);
    }

    [Fact]
    public async Task Un_envio_tardio_por_falta_de_senal_se_acepta_si_la_medicion_estaba_vigente_al_confirmar()
    {
        // La tablet confirmó a las 07:09; el envío llega a las 09:40 (2 h 31 min después).
        var r = await Enviar(Cuerpo(fin: "\"2026-11-19T07:02:00-05:00\"", registrada: "\"2026-11-19T07:09:00-05:00\""));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
    }

    [Fact]
    public async Task Todos_los_errores_se_devuelven_juntos()
    {
        var r = await Enviar("""{ "tanque": "T-0412", "altura_cm": 0 }""");
        var campos = (await Api.Leer(r)).GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("altura_cm", campos);
        Assert.Contains("temperatura_c", campos);
        Assert.Contains("antibiotico", campos);
        Assert.Contains("medicion_fin", campos);
        Assert.Contains("registrada_en", campos);
    }

    [Fact]
    public async Task Json_mal_formado_responde_400_con_el_formato_de_errores()
    {
        var r = await Enviar("{ esto no es json");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.True((await Api.Leer(r)).TryGetProperty("errores", out _));
    }

    [Fact]
    public async Task La_altura_maxima_del_tanque_es_valida_y_se_evalua_contra_el_aforo()
    {
        // 105.0 cm en T-0412 = 1178 L: altura válida, pero no cabe en TTR-412.
        var r = await Enviar(Cuerpo(altura: "105.0"));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(259, (await Api.Leer(r)).GetProperty("restante_l").GetInt32());
    }

    [Fact]
    public async Task Una_no_recoleccion_no_consume_capacidad_ni_se_rechaza_por_no_caber()
    {
        // 1178 L no cabrían, pero con antibiótico POSITIVO ni siquiera se evalúa si caben.
        var r = await Enviar(Cuerpo(altura: "105.0", antibiotico: "\"POSITIVO\""));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal("ANTIBIOTICO", (await Api.Leer(r)).GetProperty("motivo").GetString());
    }

    [Fact]
    public async Task Tolerancia_de_reloj_configurable()
    {
        using var api = new ApiFactory { Ajustes = { ["Reglas:ToleranciaRelojSegundos"] = "120" } };
        var r = await api.Recolector().PostAsync(Api.RutaRecolecciones(),
            Api.Json(Cuerpo(fin: "\"2026-11-19T09:40:30-05:00\"", registrada: "\"2026-11-19T09:41:00-05:00\"")));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
    }
}

public class ListadoTests : IDisposable
{
    private readonly ApiFactory _api = new();
    private readonly HttpClient _http;

    public ListadoTests() => _http = _api.Recolector();
    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Pagina_ordena_de_la_mas_reciente_a_la_mas_antigua_y_reporta_el_total()
    {
        var p1 = await Api.Leer(await _http.GetAsync(Api.RutaRecolecciones() + "?pagina=1&tamano=2"));
        var p3 = await Api.Leer(await _http.GetAsync(Api.RutaRecolecciones() + "?pagina=3&tamano=2"));
        var p4 = await Api.Leer(await _http.GetAsync(Api.RutaRecolecciones() + "?pagina=4&tamano=2"));

        Assert.Equal(5, p1.GetProperty("total").GetInt32());
        Assert.Equal(["T-0130", "T-0122"], p1.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("tanque").GetString()).ToArray());
        Assert.Equal(["T-0101"], p3.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("tanque").GetString()).ToArray());
        Assert.Equal(0, p4.GetProperty("items").GetArrayLength());
        Assert.Equal(259, p1.GetProperty("carga").GetProperty("restante_l").GetInt32()); // la carga es del viaje, no de la página
    }

    [Theory]
    [InlineData("?tamano=51")]
    [InlineData("?tamano=0")]
    [InlineData("?pagina=0")]
    [InlineData("?pagina=abc")]
    [InlineData("?estado=OTRO")]
    public async Task Parametros_invalidos_responden_400_con_errores(string consulta)
    {
        var r = await _http.GetAsync(Api.RutaRecolecciones() + consulta);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.True((await Api.Leer(r)).TryGetProperty("errores", out _));
    }
}

