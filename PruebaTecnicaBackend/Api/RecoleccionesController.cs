using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnicaBackend.Application;
using PruebaTecnicaBackend.Infrastructure;

namespace PruebaTecnicaBackend.Api;

[ApiController]
[Authorize]
[Route("api/v1/viajes/{viaje}/recolecciones")]
public sealed class RecoleccionesController(RegistrarRecoleccion registrar, ConsultarRecolecciones consultar) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Recolector)]
    public async Task<IActionResult> Registrar(string viaje, [FromBody] RegistrarRecoleccionSolicitud solicitud, CancellationToken ct)
    {
        var resultado = await registrar.EjecutarAsync(new RegistrarRecoleccionComando(
            viaje, Usuario(), solicitud.Tanque, solicitud.AlturaCm, solicitud.TemperaturaC,
            solicitud.Antibiotico, solicitud.MedicionFin, solicitud.RegistradaEn), ct);

        switch (resultado)
        {
            case ResultadoRegistro.Creada c:
                if (c.EsReintento) Response.Headers["Idempotent-Replay"] = "true";
                return StatusCode(StatusCodes.Status201Created, RecoleccionDto.De(c.Recoleccion));
            case ResultadoRegistro.Invalida i:
                return BadRequest(new ErroresDto(i.Errores));
            case ResultadoRegistro.NoCabe n:
                return Conflict(new NoCabeDto("NO_CABE", n.RestanteLitros));
            case ResultadoRegistro.NoEncontrado:
                return NotFound();
            default:
                throw new InvalidOperationException("Resultado no esperado.");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        string viaje, [FromQuery] string? estado, [FromQuery] int? pagina, [FromQuery] int? tamano, CancellationToken ct)
    {
        var resultado = await consultar.EjecutarAsync(new ConsultarRecoleccionesConsulta(viaje, Usuario(), estado, pagina, tamano), ct);

        return resultado switch
        {
            ResultadoConsulta.Ok ok => Ok(new PaginaDto(
                CargaDto.De(ok.Vista), ok.Items.Select(RecoleccionDto.De).ToList(), ok.Pagina, ok.Tamano, ok.Total, ok.CalculadoEn)),
            ResultadoConsulta.Invalida i => BadRequest(new ErroresDto(i.Errores)),
            _ => NotFound(),
        };
    }

    private UsuarioSesion Usuario() => new(
        User.FindFirstValue(ClaimTypes.Name) ?? "",
        User.FindFirstValue(ClaimTypes.Role) ?? "",
        User.FindFirstValue(Claims.Ruta) ?? "");
}
