using System.Net;
using System.Text.Json;

namespace PruebaTecnicaBackend.Tests;

public class DocumentacionTests : IDisposable
{
    private readonly ApiFactory _api = new();
    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task El_documento_OpenAPI_describe_el_contrato_en_snake_case_con_seguridad_bearer()
    {
        var respuesta = await _api.Cliente(null).GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        var operaciones = doc.GetProperty("paths").GetProperty("/api/v1/viajes/{viaje}/recolecciones");
        Assert.True(operaciones.TryGetProperty("post", out var post));
        Assert.True(operaciones.TryGetProperty("get", out _));
        foreach (var codigo in new[] { "201", "400", "403", "404", "409" })
            Assert.True(post.GetProperty("responses").TryGetProperty(codigo, out _), $"Falta la respuesta {codigo}");

        var esquemas = doc.GetProperty("components").GetProperty("schemas");
        Assert.True(esquemas.GetProperty("RegistrarRecoleccionSolicitud").GetProperty("properties").TryGetProperty("altura_cm", out _));
        Assert.True(esquemas.GetProperty("CargaDto").GetProperty("properties").TryGetProperty("restante_l", out _));
        Assert.Equal("bearer", doc.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString());
    }

    [Fact]
    public async Task Swagger_UI_se_sirve_en_desarrollo()
    {
        var respuesta = await _api.Cliente(null).GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("swagger-ui", await respuesta.Content.ReadAsStringAsync());
        Assert.False(respuesta.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task Fuera_de_desarrollo_no_se_publica_la_documentacion()
    {
        using var produccion = new ApiFactory { Entorno = "Production" };

        Assert.Equal(HttpStatusCode.NotFound, (await produccion.Cliente(null).GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await produccion.Cliente(null).GetAsync("/swagger/index.html")).StatusCode);
    }
}
