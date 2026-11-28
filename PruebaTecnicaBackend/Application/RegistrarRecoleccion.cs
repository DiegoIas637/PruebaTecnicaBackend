using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Application;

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

/// <summary>Caso de uso: registrar una recolección. Orquesta validación, reglas de dominio y persistencia.</summary>
public sealed class RegistrarRecoleccion(
    IRepositorioViajes repositorio,
    ICatalogo catalogo,
    IOptions<ReglasOptions> reglas,
    TimeProvider reloj,
    ILogger<RegistrarRecoleccion> log)
{
    public async Task<ResultadoRegistro> EjecutarAsync(RegistrarRecoleccionComando c, CancellationToken ct)
    {
        // Un viaje de otra ruta se trata como inexistente: no revela qué viajes existen.
        var viaje = await repositorio.ObtenerViajeAsync(c.ViajeId, ct);
        if (viaje is null || viaje.Ruta != c.Usuario.Ruta)
            return new ResultadoRegistro.NoEncontrado("viaje");

        var ahora = reloj.GetUtcNow();
        var errores = ValidadorRegistro.Validar(c, ahora, reglas.Value);
        if (errores.Count > 0)
            return new ResultadoRegistro.Invalida(errores);

        var tanque = catalogo.BuscarTanque(viaje.Ruta, c.Tanque!.Trim());
        if (tanque is null)
            return new ResultadoRegistro.NoEncontrado("tanque");

        if (tanque.Aforo.SuperaAlturaMaxima(c.AlturaCm!.Value))
            return new ResultadoRegistro.Invalida([new ErrorCampo("altura_cm",
                $"La altura máxima del tanque {tanque.Codigo} es {tanque.Aforo.AlturaMaximaCm:0.0} cm.")]);

        // Reintentos de la tablet (sin señal, envío tardío): misma clave natural, misma recolección.
        var existente = await repositorio.BuscarPorClaveAsync(viaje.Id, tanque.Codigo, c.MedicionFin!.Value, ct);
        if (existente is not null)
            return new ResultadoRegistro.Creada(existente, EsReintento: true);

        var leche = catalogo.ObtenerTipoLeche(viaje.TipoLeche);
        var evaluacion = PoliticaRecoleccion.Evaluar(tanque.Aforo, leche, c.AlturaCm.Value, c.TemperaturaC!.Value, c.Antibiotico!.Value);

        var nueva = new Recoleccion
        {
            Id = Guid.CreateVersion7(ahora),
            ViajeId = viaje.Id,
            Tanque = tanque.Codigo,
            Finca = tanque.Finca,
            CedulaEnmascarada = tanque.CedulaEnmascarada,
            Estado = evaluacion.Estado,
            Motivo = evaluacion.Motivo,
            AlturaCm = c.AlturaCm.Value,
            TemperaturaC = c.TemperaturaC.Value,
            Antibiotico = c.Antibiotico.Value,
            Litros = evaluacion.Litros,
            Gramos = evaluacion.Gramos,
            ValorCop = evaluacion.ValorCop,
            MedicionFin = c.MedicionFin.Value,
            RegistradaEn = c.RegistradaEn!.Value,
            RecibidaEn = ahora,
        };

        var guardado = await repositorio.GuardarAsync(nueva, ct);
        switch (guardado)
        {
            case ResultadoGuardado.Guardada g:
                log.LogInformation("Recolección registrada viaje={Viaje} tanque={Tanque} estado={Estado} motivo={Motivo} litros={Litros}",
                    g.Recoleccion.ViajeId, g.Recoleccion.Tanque, g.Recoleccion.Estado, g.Recoleccion.Motivo, g.Recoleccion.Litros);
                return new ResultadoRegistro.Creada(g.Recoleccion, EsReintento: false);
            case ResultadoGuardado.Repetida r:
                return new ResultadoRegistro.Creada(r.Existente, EsReintento: true);
            case ResultadoGuardado.NoCabe n:
                log.LogInformation("Recolección rechazada por capacidad viaje={Viaje} tanque={Tanque} litros={Litros} restante={Restante}",
                    viaje.Id, tanque.Codigo, evaluacion.Litros, n.RestanteLitros);
                return new ResultadoRegistro.NoCabe(n.RestanteLitros);
            default:
                throw new InvalidOperationException("Resultado de persistencia no esperado.");
        }
    }
}
