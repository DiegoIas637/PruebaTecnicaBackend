using Application.DTOs;
using Domain.Models;

namespace Application.Interfaces;

public interface ICollectionService
{
    Task<RegisterCollectionResult> RegisterAsync(string tripId, RegisterCollectionRequest request, SessionUser user, CancellationToken ct);

    Task<CollectionPageResponse> ListAsync(string tripId, ListCollectionsQuery query, SessionUser user, CancellationToken ct);
}

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
}

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}

public interface ITokenService
{
    IssuedToken Issue(User user);
}
