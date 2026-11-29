using System.Text.Json.Serialization;

namespace Application.DTOs;

public sealed class LoginRequest
{
    [JsonPropertyName("usuario")]
    public string? Username { get; set; }

    [JsonPropertyName("contrasena")]
    public string? Password { get; set; }
}

public sealed record LoginResponse(
    [property: JsonPropertyName("token")] string Token,
    [property: JsonPropertyName("tipo")] string TokenType,
    [property: JsonPropertyName("expira_en")] DateTimeOffset ExpiresAt,
    [property: JsonPropertyName("rol")] string Role,
    [property: JsonPropertyName("ruta")] string Route);

public sealed record IssuedToken(string Token, DateTimeOffset ExpiresAt);

public sealed record SessionUser(string Name, string Role, string Route);
