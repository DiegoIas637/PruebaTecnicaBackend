using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Application;

/// <summary>Reglas de negocio configurables (appsettings, sección "Reglas").</summary>
public sealed class ReglasOptions
{
    public const string Seccion = "Reglas";

    /// <summary>Una medición solo vale si el registro se confirma como máximo estos minutos después de terminarla.</summary>
    public int VigenciaMedicionMinutos { get; set; } = 20;

    /// <summary>Holgura aceptada para "no futura" por desfase del reloj de la tablet. 0 = estricto, como el contrato.</summary>
    public int ToleranciaRelojSegundos { get; set; } = 0;

    public int TamanoMaximoPagina { get; set; } = 50;

    public decimal TemperaturaMinimaC { get; set; } = -5.0m;
    public decimal TemperaturaMaximaC { get; set; } = 40.0m;
}

public sealed record UsuarioSesion(string Nombre, string Rol, string Ruta);

public static class Roles
{
    public const string Recolector = "RECOLECTOR";
    public const string CoordinadorAcopio = "COORDINADOR_ACOPIO";
}

/// <summary>Datos de referencia (tanques, aforos, carrotanques, tipos de leche). Solo lectura.</summary>
public interface ICatalogo
{
    TipoLeche ObtenerTipoLeche(string codigo);
    Tanque? BuscarTanque(string ruta, string codigo);
}

public sealed record ErrorCampo(string Campo, string Mensaje);

/// <summary>Puerto de persistencia. El adaptador garantiza que "verificar que cabe + acumular + guardar" sea atómico.</summary>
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
    /// <summary>Otro envío con la misma clave (viaje, tanque, fin de medición) ya existía: reintento idempotente.</summary>
    public sealed record Repetida(Recoleccion Existente) : ResultadoGuardado;
    public sealed record NoCabe(int RestanteLitros) : ResultadoGuardado;
}

public sealed record PaginaRecolecciones(IReadOnlyList<Recoleccion> Items, int Total);
