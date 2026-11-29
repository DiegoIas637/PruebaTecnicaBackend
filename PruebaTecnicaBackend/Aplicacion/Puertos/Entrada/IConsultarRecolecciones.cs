using PruebaTecnicaBackend.Dominio.Modelo;

namespace PruebaTecnicaBackend.Aplicacion.Puertos.Entrada;

public interface IConsultarRecolecciones
{
    Task<ResultadoConsulta> EjecutarAsync(ConsultarRecoleccionesConsulta consulta, CancellationToken ct);
}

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
