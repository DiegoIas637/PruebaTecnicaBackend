using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Adapters.Outbound.Cache;
using PruebaTecnicaBackend.Application.Ports.Outbound;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Tests;

public class CachedTripRepositoryTests : IDisposable
{
    private readonly FakeRepository _inner = new();
    private readonly MemoryCache _memory = new(new MemoryCacheOptions { SizeLimit = 100 });
    private readonly CachedTripRepository _cache;

    public CachedTripRepositoryTests() =>
        _cache = new CachedTripRepository(_inner, _memory, new TripCacheInvalidator(), Options.Create(new CacheOptions()));

    public void Dispose() => _memory.Dispose();

    [Fact]
    public async Task Second_read_of_trip_and_listing_comes_from_cache()
    {
        await _cache.GetTripAsync("V-1", default);
        await _cache.GetTripAsync("V-1", default);
        await _cache.ListAsync("V-1", null, 1, 50, default);
        await _cache.ListAsync("V-1", null, 1, 50, default);

        Assert.Equal(1, _inner.TripReads);
        Assert.Equal(1, _inner.Listings);
    }

    [Fact]
    public async Task Each_filter_and_page_combination_is_a_separate_entry()
    {
        await _cache.ListAsync("V-1", null, 1, 50, default);
        await _cache.ListAsync("V-1", CollectionStatus.NotCollected, 1, 50, default);
        await _cache.ListAsync("V-1", null, 2, 50, default);

        Assert.Equal(3, _inner.Listings);
    }

    [Fact]
    public async Task Saving_a_collection_invalidates_the_trip_and_its_listings()
    {
        await _cache.GetTripAsync("V-1", default);
        await _cache.ListAsync("V-1", null, 1, 50, default);

        await _cache.SaveAsync(Collection("V-1"), default);
        await _cache.GetTripAsync("V-1", default);
        await _cache.ListAsync("V-1", null, 1, 50, default);

        Assert.Equal(2, _inner.TripReads);
        Assert.Equal(2, _inner.Listings);
    }

    [Fact]
    public async Task Saving_on_one_trip_does_not_invalidate_others()
    {
        await _cache.GetTripAsync("V-1", default);
        await _cache.GetTripAsync("V-2", default);

        await _cache.SaveAsync(Collection("V-1"), default);
        await _cache.GetTripAsync("V-2", default);

        Assert.Equal(2, _inner.TripReads);
    }

    [Fact]
    public async Task A_capacity_rejection_does_not_invalidate_the_cache()
    {
        _inner.SaveResult = new SaveResult.DoesNotFit(98);
        await _cache.GetTripAsync("V-1", default);

        await _cache.SaveAsync(Collection("V-1"), default);
        await _cache.GetTripAsync("V-1", default);

        Assert.Equal(1, _inner.TripReads);
    }

    [Fact]
    public async Task A_missing_trip_is_not_cached()
    {
        _inner.TripExists = false;

        Assert.Null(await _cache.GetTripAsync("V-X", default));
        Assert.Null(await _cache.GetTripAsync("V-X", default));
        Assert.Equal(2, _inner.TripReads);
    }

    [Fact]
    public async Task A_read_in_flight_during_a_write_does_not_leave_stale_data_in_cache()
    {
        var gate = new TaskCompletionSource();
        _inner.ListingDelay = gate.Task;

        var slowRead = _cache.ListAsync("V-1", null, 1, 50, default);
        await _cache.SaveAsync(Collection("V-1"), default);
        gate.SetResult();
        await slowRead;

        _inner.ListingDelay = Task.CompletedTask;
        await _cache.ListAsync("V-1", null, 1, 50, default);

        Assert.Equal(2, _inner.Listings);
    }

    private static MilkCollection Collection(string trip) => new()
    {
        Id = Guid.NewGuid(), TripId = trip, Tank = "T-0412", Farm = "F", MaskedFarmerId = "XXXX6231",
        Status = CollectionStatus.Collected, HeightCm = 15m, TemperatureC = 4m, Antibiotic = AntibioticTest.Negative,
        Liters = 98, Grams = 101_136, ValueCop = 216_580,
        MeasurementEnd = DateTimeOffset.UnixEpoch, RecordedAt = DateTimeOffset.UnixEpoch, ReceivedAt = DateTimeOffset.UnixEpoch,
    };

    private sealed class FakeRepository : ITripRepository
    {
        public int TripReads;
        public int Listings;
        public bool TripExists = true;
        public Task ListingDelay = Task.CompletedTask;
        public SaveResult? SaveResult;

        public Task<Trip?> GetTripAsync(string tripId, CancellationToken ct)
        {
            Interlocked.Increment(ref TripReads);
            return Task.FromResult(TripExists
                ? new Trip { Id = tripId, Route = "R07", Plate = "TTR-412", MilkType = "VACA", CapacityLiters = 6000, PayloadGrams = 6_150_000 }
                : null);
        }

        public async Task<CollectionPage> ListAsync(string tripId, CollectionStatus? status, int page, int pageSize, CancellationToken ct)
        {
            Interlocked.Increment(ref Listings);
            await ListingDelay;
            return new CollectionPage([], 0);
        }

        public Task<MilkCollection?> FindByKeyAsync(string tripId, string tank, DateTimeOffset measurementEnd, CancellationToken ct) =>
            Task.FromResult<MilkCollection?>(null);

        public Task<SaveResult> SaveAsync(MilkCollection collection, CancellationToken ct) =>
            Task.FromResult(SaveResult ?? new SaveResult.Saved(collection));
    }
}
