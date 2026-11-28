using System.Text.Json;
using PruebaTecnicaBackend.Application;
using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Infrastructure;

/// <summary>
/// Catálogo en memoria cargado de un JSON al arrancar. Falla rápido si los datos son inconsistentes
/// (aforos desordenados, placa repetida) en vez de fallar en la madrugada, con el recolector en la finca.
/// En producción esto sería un maestro de datos; el puerto ICatalogo no cambia.
/// </summary>
public sealed class CatalogoJson : ICatalogo
{
    private readonly Dictionary<string, TipoLeche> _leches;
    private readonly Dictionary<string, Carrotanque> _carrotanques;
    private readonly Dictionary<(string Ruta, string Codigo), Tanque> _tanques;

    private CatalogoJson(
        Dictionary<string, TipoLeche> leches,
        Dictionary<string, Carrotanque> carrotanques,
        Dictionary<(string, string), Tanque> tanques)
    {
        _leches = leches;
        _carrotanques = carrotanques;
        _tanques = tanques;
    }

    public TipoLeche ObtenerTipoLeche(string codigo) =>
        _leches.TryGetValue(codigo, out var l) ? l : throw new InvalidOperationException($"Tipo de leche desconocido: {codigo}.");

    public Carrotanque ObtenerCarrotanque(string placa) =>
        _carrotanques.TryGetValue(placa, out var c) ? c : throw new InvalidOperationException($"Carrotanque desconocido: {placa}.");

    public Tanque? BuscarTanque(string ruta, string codigo) =>
        _tanques.TryGetValue((ruta, codigo.ToUpperInvariant()), out var t) ? t : null;

    public static CatalogoJson Cargar(string rutaArchivo)
    {
        using var stream = File.OpenRead(rutaArchivo);
        var dto = JsonSerializer.Deserialize<CatalogoDto>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                  ?? throw new InvalidOperationException("Catálogo vacío.");

        var leches = dto.TiposLeche.ToDictionary(
            l => l.Codigo,
            l => new TipoLeche(l.Codigo, l.DensidadGramosPorLitro, l.PrecioCopPorLitro, l.BonificacionFrioCopPorLitro,
                l.TemperaturaBonificacionMaximaC, l.TemperaturaMaximaAceptableC));
        var carrotanques = dto.Carrotanques.ToDictionary(c => c.Placa, c => new Carrotanque(c.Placa, c.CapacidadLitros, c.CargaUtilKg));
        var tanques = dto.Tanques.ToDictionary(
            t => (t.Ruta, t.Codigo.ToUpperInvariant()),
            t => new Tanque(t.Codigo.ToUpperInvariant(), t.Ruta, t.Finca, t.Cedula,
                new TablaAforo(t.Aforo.Select(f => (f[0], (int)f[1])))));

        return new CatalogoJson(leches, carrotanques, tanques);
    }

    private sealed record CatalogoDto(List<LecheDto> TiposLeche, List<CarrotanqueDto> Carrotanques, List<TanqueDto> Tanques);
    private sealed record LecheDto(string Codigo, int DensidadGramosPorLitro, int PrecioCopPorLitro, int BonificacionFrioCopPorLitro,
        decimal TemperaturaBonificacionMaximaC, decimal TemperaturaMaximaAceptableC);
    private sealed record CarrotanqueDto(string Placa, int CapacidadLitros, int CargaUtilKg);
    private sealed record TanqueDto(string Codigo, string Ruta, string Finca, string Cedula, List<decimal[]> Aforo);
}
