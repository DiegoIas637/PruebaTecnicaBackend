using Domain.Models;

namespace Infrastructure.Common;

public static class CacheKeys
{
    public const string Catalog = "catalog";

    public static string Trip(string tripId) => $"trip:{tripId}";

    public static string CollectionPage(string tripId, CollectionStatus? status, int page, int pageSize) =>
        $"collections:{tripId}:{status}:{page}:{pageSize}";
}
