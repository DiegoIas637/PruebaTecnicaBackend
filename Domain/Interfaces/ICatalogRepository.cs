using Domain.Models;

namespace Domain.Interfaces;

public interface ICatalogRepository
{
    Task<MilkType> GetMilkTypeAsync(string code, CancellationToken ct);

    Task<FarmTank?> FindTankAsync(string route, string code, CancellationToken ct);
}
