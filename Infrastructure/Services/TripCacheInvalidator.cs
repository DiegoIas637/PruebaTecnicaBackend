using System.Collections.Concurrent;
using Infrastructure.Interfaces;
using Microsoft.Extensions.Primitives;

namespace Infrastructure.Services;

public sealed class TripCacheInvalidator : ITripCacheInvalidator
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
