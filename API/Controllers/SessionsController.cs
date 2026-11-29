using System.Security.Claims;
using Application.DTOs;
using Application.Interfaces;
using Infrastructure.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

[ApiController]
[AllowAnonymous]
[Produces("application/json")]
[Tags("Sesiones")]
[Route("api/v1/sesiones")]
public sealed class SessionsController(IAuthService auth) : ControllerBase
{
    public const string LoginRateLimitPolicy = "login";

    [HttpPost]
    [Consumes("application/json")]
    [EnableRateLimiting(LoginRateLimitPolicy)]
    [EndpointSummary("Inicia sesión y devuelve el token Bearer")]
    [EndpointDescription("Valida usuario y contraseña (hash BCrypt) y emite un JWT con el rol y la ruta del usuario.")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorsResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public Task<LoginResponse> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        auth.LoginAsync(request, ct);
}

public static class SessionUserExtensions
{
    public static SessionUser ToSessionUser(this ClaimsPrincipal principal) => new(
        principal.FindFirstValue(JwtClaims.Name) ?? "",
        principal.FindFirstValue(JwtClaims.Role) ?? "",
        principal.FindFirstValue(JwtClaims.Route) ?? "");
}
