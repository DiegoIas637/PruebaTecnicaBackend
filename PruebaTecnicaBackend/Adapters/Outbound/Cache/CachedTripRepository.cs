using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using PruebaTecnicaBackend.Application.Ports.Outbound;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Outbound.Cache;

public sealed class CacheOptions
{
    public const string Section = "Cache";

    public bool Enabled { get; set; } = true;

    public int DurationSeconds { get; set; } = 30;

    public long MaxEntries { get; set; } = 10_000;
}

public sealed class TripCacheInvalidator
{
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _versions = new();

    public IChangeToken TokenFor(string tripId) =>
        new CancellationChangeToken(_versions.GetOrAdd(tripId, _ => new CancellationTokenSource()).Token);

    public void Invalidate(string tripId)
    {
        if (_versions.TryRemove(tripId, out var previous))
        {
            previous.Cancel();
            previous.Dispose();
        }
    }
}

public sealed class CachedTripRepository(
    ITripRepository inner,
    IMemoryCache cache,
    TripCacheInvalidator invalidator,
    IOptions<CacheOptions> options) : ITripRepository
{
    public Task<Trip?> GetTripAsync(string tripId, CancellationToken ct) =>
        GetOrLoadAsync($"trip:{tripId}", tripId, () => inner.GetTripAsync(tripId, ct));

    public async Task<CollectionPage> ListAsync(string tripId, CollectionStatus? status, int page, int pageSize, CancellationToken ct) =>
        (await GetOrLoadAsync<CollectionPage>($"collections:{tripId}:{status}:{page}:{pageSize}", tripId,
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
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(options.Value.DurationSeconds);
        entry.AddExpirationToken(token);
        return value;
    }
}
