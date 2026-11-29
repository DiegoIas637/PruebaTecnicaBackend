using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Application.Ports.Outbound;

public interface ICatalog
{
    MilkType GetMilkType(string code);

    FarmTank? FindTank(string route, string code);
}
