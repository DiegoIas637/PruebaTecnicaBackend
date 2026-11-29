using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Configuration;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    [Required, MinLength(32)]
    public string SigningKey { get; set; } = "";

    [Range(1, 24 * 60)]
    public int ExpirationMinutes { get; set; } = 720;
}

public sealed class CacheOptions
{
    public const string Section = "Cache";

    public bool Enabled { get; set; } = true;

    [Range(1, 3600)]
    public int TripDurationSeconds { get; set; } = 30;

    [Range(1, 86400)]
    public int CatalogDurationSeconds { get; set; } = 600;

    [Range(1, long.MaxValue)]
    public long MaxEntries { get; set; } = 10_000;
}

public sealed class PasswordHashingOptions
{
    public const string Section = "PasswordHashing";

    [Range(10, 16)]
    public int WorkFactor { get; set; } = 12;
}

public static class JwtClaims
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Role = "role";
    public const string Route = "route";
}
