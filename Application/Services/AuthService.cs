using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher hasher,
    ITokenService tokens,
    ILogger<AuthService> log) : IAuthService
{
    private static string? _dummyHash;

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var errors = new List<FieldError>();
        if (string.IsNullOrWhiteSpace(request.Username))
            errors.Add(new(ContractFields.Username, "El usuario es obligatorio."));
        if (string.IsNullOrEmpty(request.Password))
            errors.Add(new(ContractFields.Password, "La contraseña es obligatoria."));
        if (errors.Count > 0)
            throw new ValidationException(errors);

        var user = await users.FindByUsernameAsync(request.Username!.Trim(), ct);
        var passwordMatches = hasher.Verify(request.Password!, user?.PasswordHash ?? DummyHash());
        if (user is null || !user.IsActive || !passwordMatches)
        {
            log.LogWarning("Failed login attempt for username={Username}", request.Username.Trim());
            throw new InvalidCredentialsException();
        }

        var issued = tokens.Issue(user);
        log.LogInformation("User {Username} signed in with role={Role} route={Route}", user.Username, user.Role, user.Route);
        return new LoginResponse(issued.Token, "Bearer", issued.ExpiresAt, user.Role, user.Route);
    }

    private string DummyHash() =>
        LazyInitializer.EnsureInitialized(ref _dummyHash, () => hasher.Hash(Guid.NewGuid().ToString("N")));
}
