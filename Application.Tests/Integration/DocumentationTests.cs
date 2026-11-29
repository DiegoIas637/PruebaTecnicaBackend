using System.Net;
using System.Text.Json;

namespace Application.Tests.Integration;

public class DocumentationTests : IntegrationTest
{
    [Fact]
    public async Task OpenApi_document_describes_the_spanish_contract_with_bearer_security()
    {
        var response = await ApiHost.Anonymous().GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var text = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(text).RootElement;
        var paths = doc.GetProperty("paths");
        var operations = paths.GetProperty("/api/v1/viajes/{viaje}/recolecciones");
        Assert.True(operations.TryGetProperty("post", out var post));
        Assert.True(operations.TryGetProperty("get", out var get));
        Assert.True(paths.TryGetProperty("/api/v1/sesiones", out _));
        foreach (var code in new[] { "201", "400", "403", "404", "409" })
            Assert.True(post.GetProperty("responses").TryGetProperty(code, out _), $"Missing response {code}");

        var queryParameters = get.GetProperty("parameters").EnumerateArray().Select(p => p.GetProperty("name").GetString()).ToList();
        Assert.Contains("estado", queryParameters);
        Assert.Contains("pagina", queryParameters);
        Assert.Contains("tamano", queryParameters);

        var schemas = doc.GetProperty("components").GetProperty("schemas");
        Assert.True(schemas.GetProperty("RegisterCollectionRequest").GetProperty("properties").TryGetProperty("altura_cm", out _));
        Assert.True(schemas.GetProperty("TripLoadResponse").GetProperty("properties").TryGetProperty("restante_l", out _));
        Assert.Contains("NEGATIVO | POSITIVO", text);
        Assert.Equal("bearer", doc.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString());
    }

    [Fact]
    public async Task Swagger_ui_is_served_in_development()
    {
        var response = await ApiHost.Anonymous().GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("swagger-ui", await response.Content.ReadAsStringAsync());
        Assert.False(response.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task Documentation_is_not_published_outside_development()
    {
        await using var production = new ApiFactory
        {
            EnvironmentName = "Production",
            Settings = { ["Jwt:SigningKey"] = "production-test-signing-key-0123456789abcdef" },
        };

        Assert.Equal(HttpStatusCode.NotFound, (await production.Anonymous().GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await production.Anonymous().GetAsync("/swagger/index.html")).StatusCode);
    }

    [Fact]
    public async Task The_api_refuses_to_start_without_a_signing_key()
    {
        await using var misconfigured = new ApiFactory { EnvironmentName = "Production" };

        var error = Assert.ThrowsAny<Exception>(() => misconfigured.Anonymous());
        Assert.Contains("SigningKey", error.ToString());
    }
}
