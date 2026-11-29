using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Services;
using Domain.Interfaces;
using Domain.Models;
using Infrastructure.Configuration;
using Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Application.Tests.Unit;

public class AuthServiceTests
{
    private readonly CountingHasher _hasher = new();
    private readonly FakeUsers _users = new();
    private readonly AuthService _service;

    public AuthServiceTests() =>
        _service = new AuthService(_users, _hasher, new FakeTokens(), NullLogger<AuthService>.Instance);

    [Fact]
    public async Task An_unknown_user_still_verifies_a_hash_so_timing_does_not_reveal_valid_usernames()
    {
        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            _service.LoginAsync(new LoginRequest { Username = "nadie", Password = "x" }, default));

        Assert.Equal(1, _hasher.Verifications);
    }

    [Fact]
    public async Task An_inactive_user_cannot_sign_in_even_with_the_right_password()
    {
        _users.User = _users.User! with { IsActive = false };

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            _service.LoginAsync(new LoginRequest { Username = "recolector.r07", Password = "ok" }, default));
    }

    [Fact]
    public async Task Valid_credentials_issue_a_token_with_role_and_route()
    {
        var response = await _service.LoginAsync(new LoginRequest { Username = " recolector.r07 ", Password = "ok" }, default);

        Assert.Equal("token-for-recolector.r07", response.Token);
        Assert.Equal("RECOLECTOR", response.Role);
        Assert.Equal("R07", response.Route);
    }

    private sealed class CountingHasher : IPasswordHasher
    {
        public int Verifications;
        public string Hash(string password) => $"hash:{password}";
        public bool Verify(string password, string hash)
        {
            Interlocked.Increment(ref Verifications);
            return hash == $"hash:{password}";
        }
    }

    private sealed class FakeUsers : IUserRepository
    {
        public User? User = new(Guid.NewGuid(), "recolector.r07", "hash:ok", Roles.Collector, "R07", true);

        public Task<User?> FindByUsernameAsync(string username, CancellationToken ct) =>
            Task.FromResult(User is not null && User.Username == username ? User : null);
    }

    private sealed class FakeTokens : ITokenService
    {
        public IssuedToken Issue(User user) => new($"token-for-{user.Username}", DateTimeOffset.UnixEpoch);
    }
}

public class BCryptPasswordHasherTests
{
    private readonly BCryptPasswordHasher _hasher = new(Options.Create(new PasswordHashingOptions { WorkFactor = 10 }));

    [Fact]
    public void Hash_uses_bcrypt_with_a_random_salt_and_verifies()
    {
        var first = _hasher.Hash("Secreta.123");
        var second = _hasher.Hash("Secreta.123");

        Assert.StartsWith("$2a$10$", first);
        Assert.NotEqual(first, second);
        Assert.True(_hasher.Verify("Secreta.123", first));
        Assert.False(_hasher.Verify("secreta.123", first));
    }

    [Fact]
    public void A_malformed_hash_never_verifies() =>
        Assert.False(_hasher.Verify("Secreta.123", "not-a-bcrypt-hash"));
}
