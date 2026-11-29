using Microsoft.Extensions.Primitives;

namespace Infrastructure.Interfaces;

public interface ITripCacheInvalidator
{
    IChangeToken TokenFor(string tripId);

    void Invalidate(string tripId);
}
