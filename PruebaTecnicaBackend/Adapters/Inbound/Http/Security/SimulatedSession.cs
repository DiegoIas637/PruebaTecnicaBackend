using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace PruebaTecnicaBackend.Adapters.Inbound.Http.Security;

public sealed class SessionOptions
{
    public const string Section = "Sessions";

    public Dictionary<string, ConfiguredSession> Tokens { get; set; } = [];
}

public sealed record ConfiguredSession(string User, string Role, string Route);

public static class SessionClaims
{
    public const string Route = "route";
}

public sealed class SimulatedSessionHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<SessionOptions> sessions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "SimulatedSession";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var values))
            return Task.FromResult(AuthenticateResult.NoResult());

        var header = values.ToString();
        const string prefix = "Bearer ";
        if (!header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.Fail("Unsupported scheme."));

        var token = header[prefix.Length..].Trim();
        if (!sessions.Value.Tokens.TryGetValue(token, out var session))
            return Task.FromResult(AuthenticateResult.Fail("Invalid token."));

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, session.User), new Claim(ClaimTypes.Role, session.Role), new Claim(SessionClaims.Route, session.Route)],
            SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
