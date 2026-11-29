using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Adaptadores.Salida.Cache;
using PruebaTecnicaBackend.Aplicacion.Puertos.Salida;
using PruebaTecnicaBackend.Dominio.Modelo;

namespace PruebaTecnicaBackend.Tests;

public class RepositorioViajesConCacheTests : IDisposable
{
    private readonly RepositorioFalso _interno = new();
    private readonly MemoryCache _memoria = new(new MemoryCacheOptions { SizeLimit = 100 });
    private readonly RepositorioViajesConCache _cache;

    public RepositorioViajesConCacheTests() =>
        _cache = new RepositorioViajesConCache(_interno, _memoria, new InvalidadorCacheViajes(), Options.Create(new CacheOptions()));

    public void Dispose() => _memoria.Dispose();

    [Fact]
    public async Task La_segunda_lectura_del_viaje_y_del_listado_sale_de_la_cache()
    {
        await _cache.ObtenerViajeAsync("V-1", default);
        await _cache.ObtenerViajeAsync("V-1", default);
        await _cache.ListarAsync("V-1", null, 1, 50, default);
        await _cache.ListarAsync("V-1", null, 1, 50, default);

        Assert.Equal(1, _interno.LecturasViaje);
        Assert.Equal(1, _interno.Listados);
    }

    [Fact]
    public async Task Cada_combinacion_de_filtro_y_pagina_es_una_entrada_distinta()
    {
        await _cache.ListarAsync("V-1", null, 1, 50, default);
        await _cache.ListarAsync("V-1", EstadoRecoleccion.NoRecolectada, 1, 50, default);
        await _cache.ListarAsync("V-1", null, 2, 50, default);

        Assert.Equal(3, _interno.Listados);
    }

    [Fact]
    public async Task Guardar_una_recoleccion_invalida_el_viaje_y_sus_listados()
    {
        await _cache.ObtenerViajeAsync("V-1", default);
        await _cache.ListarAsync("V-1", null, 1, 50, default);

        await _cache.GuardarAsync(Recoleccion("V-1"), default);
        await _cache.ObtenerViajeAsync("V-1", default);
        await _cache.ListarAsync("V-1", null, 1, 50, default);

        Assert.Equal(2, _interno.LecturasViaje);
        Assert.Equal(2, _interno.Listados);
    }

    [Fact]
    public async Task Guardar_en_un_viaje_no_invalida_los_demas()
    {
        await _cache.ObtenerViajeAsync("V-1", default);
        await _cache.ObtenerViajeAsync("V-2", default);

        await _cache.GuardarAsync(Recoleccion("V-1"), default);
        await _cache.ObtenerViajeAsync("V-2", default);

        Assert.Equal(2, _interno.LecturasViaje);
    }

    [Fact]
    public async Task Un_rechazo_por_capacidad_no_invalida_la_cache()
    {
        _interno.ResultadoGuardar = new ResultadoGuardado.NoCabe(98);
        await _cache.ObtenerViajeAsync("V-1", default);

        await _cache.GuardarAsync(Recoleccion("V-1"), default);
        await _cache.ObtenerViajeAsync("V-1", default);

        Assert.Equal(1, _interno.LecturasViaje);
    }

    [Fact]
    public async Task Un_viaje_inexistente_no_se_guarda_en_cache()
    {
        _interno.ViajeExiste = false;

        Assert.Null(await _cache.ObtenerViajeAsync("V-X", default));
        Assert.Null(await _cache.ObtenerViajeAsync("V-X", default));
        Assert.Equal(2, _interno.LecturasViaje);
    }

    [Fact]
    public async Task Una_lectura_en_curso_durante_una_escritura_no_deja_datos_viejos_en_cache()
    {
        var bloqueo = new TaskCompletionSource();
        _interno.EsperaListado = bloqueo.Task;

        var lecturaLenta = _cache.ListarAsync("V-1", null, 1, 50, default);
        await _cache.GuardarAsync(Recoleccion("V-1"), default);
        bloqueo.SetResult();
        await lecturaLenta;

        _interno.EsperaListado = Task.CompletedTask;
        await _cache.ListarAsync("V-1", null, 1, 50, default);

        Assert.Equal(2, _interno.Listados);
    }

    private static Recoleccion Recoleccion(string viaje) => new()
    {
        Id = Guid.NewGuid(), ViajeId = viaje, Tanque = "T-0412", Finca = "F", CedulaEnmascarada = "XXXX6231",
        Estado = EstadoRecoleccion.Recolectada, AlturaCm = 15m, TemperaturaC = 4m, Antibiotico = Antibiotico.Negativo,
        Litros = 98, Gramos = 101_136, ValorCop = 216_580,
        MedicionFin = DateTimeOffset.UnixEpoch, RegistradaEn = DateTimeOffset.UnixEpoch, RecibidaEn = DateTimeOffset.UnixEpoch,
    };

    private sealed class RepositorioFalso : IRepositorioViajes
    {
        public int LecturasViaje;
        public int Listados;
        public bool ViajeExiste = true;
        public Task EsperaListado = Task.CompletedTask;
        public ResultadoGuardado? ResultadoGuardar;

        public Task<Viaje?> ObtenerViajeAsync(string viajeId, CancellationToken ct)
        {
            Interlocked.Increment(ref LecturasViaje);
            return Task.FromResult(ViajeExiste
                ? new Viaje { Id = viajeId, Ruta = "R07", Placa = "TTR-412", TipoLeche = "VACA", CapacidadLitros = 6000, CargaUtilGramos = 6_150_000 }
                : null);
        }

        public async Task<PaginaRecolecciones> ListarAsync(string viajeId, EstadoRecoleccion? estado, int pagina, int tamano, CancellationToken ct)
        {
            Interlocked.Increment(ref Listados);
            await EsperaListado;
            return new PaginaRecolecciones([], 0);
        }

        public Task<Recoleccion?> BuscarPorClaveAsync(string viajeId, string tanque, DateTimeOffset medicionFin, CancellationToken ct) =>
            Task.FromResult<Recoleccion?>(null);

        public Task<ResultadoGuardado> GuardarAsync(Recoleccion recoleccion, CancellationToken ct) =>
            Task.FromResult(ResultadoGuardar ?? new ResultadoGuardado.Guardada(recoleccion));
    }
}
