using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace PruebaTecnicaBackend.Infrastructure;

public sealed class SesionesOptions
{
    public const string Seccion = "Sesiones";

    /// <summary>Token opaco de ejemplo → identidad. Solo para desarrollo y pruebas; en producción la sección no existe.</summary>
    public Dictionary<string, SesionConfigurada> Tokens { get; set; } = [];
}

public sealed record SesionConfigurada(string Usuario, string Rol, string Ruta);

public static class Claims
{
    public const string Ruta = "ruta";
}

/// <summary>
/// Simula la sesión corporativa: el token del encabezado Authorization: Bearer identifica usuario, rol y ruta.
/// Se reemplazaría por AddJwtBearer validando el token del proveedor de identidad (ver DECISIONES.md); los claims
/// (rol y ruta) y las políticas de autorización del controlador no cambian.
/// </summary>
public sealed class SesionSimuladaHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<SesionesOptions> sesiones)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Esquema = "SesionSimulada";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var valores))
            return Task.FromResult(AuthenticateResult.NoResult());

        var encabezado = valores.ToString();
        const string prefijo = "Bearer ";
        if (!encabezado.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.Fail("Esquema no soportado."));

        var token = encabezado[prefijo.Length..].Trim();
        if (!sesiones.Value.Tokens.TryGetValue(token, out var s))
            return Task.FromResult(AuthenticateResult.Fail("Token inválido."));

        var identidad = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, s.Usuario), new Claim(ClaimTypes.Role, s.Rol), new Claim(Claims.Ruta, s.Ruta)],
            Esquema);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Esquema)));
    }
}
