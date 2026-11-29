using PruebaTecnicaBackend.Adaptadores.Entrada.Http;
using PruebaTecnicaBackend.Adaptadores.Entrada.Http.Seguridad;
using PruebaTecnicaBackend.Adaptadores.Salida.Cache;
using PruebaTecnicaBackend.Adaptadores.Salida.Catalogo;
using PruebaTecnicaBackend.Adaptadores.Salida.Persistencia;
using PruebaTecnicaBackend.Aplicacion;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AgregarAplicacion(builder.Configuration)
    .AgregarCatalogoJson(builder.Configuration)
    .AgregarPersistenciaSqlite(builder.Configuration)
    .AgregarCacheEnMemoria(builder.Configuration)
    .AgregarAdaptadorHttp()
    .AgregarSesionSimulada(builder.Configuration)
    .AddOpenApi();

var app = builder.Build();

await app.PrepararBaseDeDatosAsync();

app.UsarCabecerasDeSeguridad();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
