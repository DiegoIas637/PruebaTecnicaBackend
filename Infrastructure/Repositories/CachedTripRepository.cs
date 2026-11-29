using Domain.Interfaces;
using Domain.Models;
using Infrastructure.Common;
using Infrastructure.Configuration;
using Infrastructure.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Infrastructure.Repositories;

public sealed class CachedTripRepository(
    ITripRepository inner,
    IMemoryCache cache,
    ITripCacheInvalidator invalidator,
    IOptions<CacheOptions> options) : ITripRepository
{
    public Task<Trip?> GetTripAsync(string tripId, CancellationToken ct) =>
        GetOrLoadAsync(CacheKeys.Trip(tripId), tripId, () => inner.GetTripAsync(tripId, ct));

    public async Task<CollectionPage> ListAsync(string tripId, CollectionStatus? status, int page, int pageSize, CancellationToken ct) =>
        (await GetOrLoadAsync<CollectionPage>(CacheKeys.CollectionPage(tripId, status, page, pageSize), tripId,
            async () => await inner.ListAsync(tripId, status, page, pageSize, ct)))!;

    public Task<MilkCollection?> FindByKeyAsync(string tripId, string tank, DateTimeOffset measurementEnd, CancellationToken ct) =>
        inner.FindByKeyAsync(tripId, tank, measurementEnd, ct);

    public async Task<SaveResult> SaveAsync(MilkCollection collection, CancellationToken ct)
    {
        var result = await inner.SaveAsync(collection, ct);
        if (result is SaveResult.Saved)
            invalidator.Invalidate(collection.TripId);
        return result;
    }

    private async Task<T?> GetOrLoadAsync<T>(string key, string tripId, Func<Task<T?>> load) where T : class
    {
        if (cache.TryGetValue(key, out T? cached))
            return cached;

        var token = invalidator.TokenFor(tripId);
        var value = await load();
        if (value is null)
            return null;

        using var entry = cache.CreateEntry(key);
        entry.Value = value;
        entry.Size = 1;
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(options.Value.TripDurationSeconds);
        entry.AddExpirationToken(token);
        return value;
    }
}
