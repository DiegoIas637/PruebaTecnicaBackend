using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using PruebaTecnicaBackend.Aplicacion.Puertos.Salida;
using PruebaTecnicaBackend.Dominio.Modelo;

namespace PruebaTecnicaBackend.Adaptadores.Salida.Cache;

public sealed class CacheOptions
{
    public const string Seccion = "Cache";

    public bool Habilitada { get; set; } = true;

    public int DuracionSegundos { get; set; } = 30;

    public long LimiteEntradas { get; set; } = 10_000;
}

public sealed class InvalidadorCacheViajes
{
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _versiones = new();

    public IChangeToken TokenDe(string viajeId) =>
        new CancellationChangeToken(_versiones.GetOrAdd(viajeId, _ => new CancellationTokenSource()).Token);

    public void Invalidar(string viajeId)
    {
        if (_versiones.TryRemove(viajeId, out var anterior))
        {
            anterior.Cancel();
            anterior.Dispose();
        }
    }
}

public sealed class RepositorioViajesConCache(
    IRepositorioViajes interno,
    IMemoryCache cache,
    InvalidadorCacheViajes invalidador,
    IOptions<CacheOptions> opciones) : IRepositorioViajes
{
    public Task<Viaje?> ObtenerViajeAsync(string viajeId, CancellationToken ct) =>
        ObtenerOCrearAsync($"viaje:{viajeId}", viajeId, () => interno.ObtenerViajeAsync(viajeId, ct));

    public async Task<PaginaRecolecciones> ListarAsync(string viajeId, EstadoRecoleccion? estado, int pagina, int tamano, CancellationToken ct) =>
        (await ObtenerOCrearAsync<PaginaRecolecciones>($"recolecciones:{viajeId}:{estado}:{pagina}:{tamano}", viajeId,
            async () => await interno.ListarAsync(viajeId, estado, pagina, tamano, ct)))!;

    public Task<Recoleccion?> BuscarPorClaveAsync(string viajeId, string tanque, DateTimeOffset medicionFin, CancellationToken ct) =>
        interno.BuscarPorClaveAsync(viajeId, tanque, medicionFin, ct);

    public async Task<ResultadoGuardado> GuardarAsync(Recoleccion recoleccion, CancellationToken ct)
    {
        var resultado = await interno.GuardarAsync(recoleccion, ct);
        if (resultado is ResultadoGuardado.Guardada)
            invalidador.Invalidar(recoleccion.ViajeId);
        return resultado;
    }

    private async Task<T?> ObtenerOCrearAsync<T>(string clave, string viajeId, Func<Task<T?>> cargar) where T : class
    {
        if (cache.TryGetValue(clave, out T? enCache))
            return enCache;

        var token = invalidador.TokenDe(viajeId);
        var valor = await cargar();
        if (valor is null)
            return null;

        using var entrada = cache.CreateEntry(clave);
        entrada.Value = valor;
        entrada.Size = 1;
        entrada.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(opciones.Value.DuracionSegundos);
        entrada.AddExpirationToken(token);
        return valor;
    }
}
