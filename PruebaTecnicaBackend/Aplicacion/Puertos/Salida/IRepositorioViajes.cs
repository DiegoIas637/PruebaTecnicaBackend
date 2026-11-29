using PruebaTecnicaBackend.Dominio.Modelo;

namespace PruebaTecnicaBackend.Aplicacion.Puertos.Salida;

public interface IRepositorioViajes
{
    Task<Viaje?> ObtenerViajeAsync(string viajeId, CancellationToken ct);

    Task<Recoleccion?> BuscarPorClaveAsync(string viajeId, string tanque, DateTimeOffset medicionFin, CancellationToken ct);

    Task<ResultadoGuardado> GuardarAsync(Recoleccion recoleccion, CancellationToken ct);

    Task<PaginaRecolecciones> ListarAsync(string viajeId, EstadoRecoleccion? estado, int pagina, int tamano, CancellationToken ct);
}

public abstract record ResultadoGuardado
{
    public sealed record Guardada(Recoleccion Recoleccion) : ResultadoGuardado;
    public sealed record Repetida(Recoleccion Existente) : ResultadoGuardado;
    public sealed record NoCabe(int RestanteLitros) : ResultadoGuardado;
}

public sealed record PaginaRecolecciones(IReadOnlyList<Recoleccion> Items, int Total);
