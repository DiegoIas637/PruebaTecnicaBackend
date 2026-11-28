using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Application;

public sealed record ConsultarRecoleccionesConsulta(
    string ViajeId, UsuarioSesion Usuario, string? Estado, int? Pagina, int? Tamano);

public sealed record VistaViaje(Viaje Viaje, CargaViaje Carga);

public abstract record ResultadoConsulta
{
    public sealed record Ok(
        VistaViaje Vista, IReadOnlyList<Recoleccion> Items, int Pagina, int Tamano, int Total, DateTimeOffset CalculadoEn) : ResultadoConsulta;
    public sealed record Invalida(IReadOnlyList<ErrorCampo> Errores) : ResultadoConsulta;
    public sealed record NoEncontrado : ResultadoConsulta;
}

public sealed class ConsultarRecolecciones(
    IRepositorioViajes repositorio,
    ICatalogo catalogo,
    IOptions<ReglasOptions> reglas,
    TimeProvider reloj)
{
    public async Task<ResultadoConsulta> EjecutarAsync(ConsultarRecoleccionesConsulta q, CancellationToken ct)
    {
        var viaje = await repositorio.ObtenerViajeAsync(q.ViajeId, ct);
        if (viaje is null || viaje.Ruta != q.Usuario.Ruta)
            return new ResultadoConsulta.NoEncontrado();

        var errores = new List<ErrorCampo>();
        EstadoRecoleccion? estado = null;
        if (!string.IsNullOrEmpty(q.Estado))
        {
            if (q.Estado == "RECOLECTADA") estado = EstadoRecoleccion.Recolectada;
            else if (q.Estado == "NO_RECOLECTADA") estado = EstadoRecoleccion.NoRecolectada;
            else errores.Add(new("estado", "El estado debe ser RECOLECTADA o NO_RECOLECTADA."));
        }

        var pagina = q.Pagina ?? 1;
        var tamano = q.Tamano ?? reglas.Value.TamanoMaximoPagina;
        if (pagina < 1) errores.Add(new("pagina", "La página debe ser 1 o mayor."));
        if (tamano < 1 || tamano > reglas.Value.TamanoMaximoPagina)
            errores.Add(new("tamano", $"El tamaño debe estar entre 1 y {reglas.Value.TamanoMaximoPagina}."));
        if (errores.Count > 0)
            return new ResultadoConsulta.Invalida(errores);

        // El viaje se lee antes que la página: la carga nunca queda "por delante" de los ítems listados.
        var densidad = catalogo.ObtenerTipoLeche(viaje.TipoLeche).DensidadGramosPorLitro;
        var pag = await repositorio.ListarAsync(viaje.Id, estado, pagina, tamano, ct);
        return new ResultadoConsulta.Ok(new VistaViaje(viaje, viaje.Carga(densidad)), pag.Items, pagina, tamano, pag.Total, reloj.GetUtcNow());
    }
}
