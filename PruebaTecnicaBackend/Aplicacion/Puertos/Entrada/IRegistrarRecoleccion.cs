using PruebaTecnicaBackend.Dominio.Modelo;

namespace PruebaTecnicaBackend.Aplicacion.Puertos.Entrada;

public interface IRegistrarRecoleccion
{
    Task<ResultadoRegistro> EjecutarAsync(RegistrarRecoleccionComando comando, CancellationToken ct);
}

public sealed record RegistrarRecoleccionComando(
    string ViajeId,
    UsuarioSesion Usuario,
    string? Tanque,
    decimal? AlturaCm,
    decimal? TemperaturaC,
    Antibiotico? Antibiotico,
    DateTimeOffset? MedicionFin,
    DateTimeOffset? RegistradaEn);

public abstract record ResultadoRegistro
{
    public sealed record Creada(Recoleccion Recoleccion, bool EsReintento) : ResultadoRegistro;
    public sealed record Invalida(IReadOnlyList<ErrorCampo> Errores) : ResultadoRegistro;
    public sealed record NoEncontrado(string Recurso) : ResultadoRegistro;
    public sealed record NoCabe(int RestanteLitros) : ResultadoRegistro;
}
