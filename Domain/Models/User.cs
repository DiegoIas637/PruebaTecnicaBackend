namespace Domain.Models;

public sealed record User(Guid Id, string Username, string PasswordHash, string Role, string Route, bool IsActive);

public static class Roles
{
    public const string Collector = "RECOLECTOR";
    public const string StorageCoordinator = "COORDINADOR_ACOPIO";
}
