using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnicaBackend.Adaptadores.Entrada.Http.Seguridad;
using PruebaTecnicaBackend.Aplicacion.Puertos.Entrada;

namespace PruebaTecnicaBackend.Adaptadores.Entrada.Http;

[ApiController]
[Authorize]
[Produces("application/json")]
[Tags("Recolecciones")]
[Route("api/v1/viajes/{viaje}/recolecciones")]
public sealed class RecoleccionesController(IRegistrarRecoleccion registrar, IConsultarRecolecciones consultar) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Recolector)]
    [Consumes("application/json")]
    [EndpointSummary("Registra una recolección del viaje")]
    [EndpointDescription("Solo RECOLECTOR de la ruta del viaje. Un reintento con el mismo tanque y fin de medición devuelve la recolección existente.")]
    [ProducesResponseType<RecoleccionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<NoCabeDto>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(string viaje, [FromBody] RegistrarRecoleccionSolicitud solicitud, CancellationToken ct)
    {
        var resultado = await registrar.EjecutarAsync(new RegistrarRecoleccionComando(
            viaje, Usuario(), solicitud.Tanque, solicitud.AlturaCm, solicitud.TemperaturaC,
            solicitud.Antibiotico, solicitud.MedicionFin, solicitud.RegistradaEn), ct);

        switch (resultado)
        {
            case ResultadoRegistro.Creada c:
                if (c.EsReintento)
                    Response.Headers["Idempotent-Replay"] = "true";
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
    [EndpointSummary("Lista las recolecciones del viaje con su carga")]
    [EndpointDescription("Paginado y filtrable por estado (RECOLECTADA | NO_RECOLECTADA). Tamaño máximo 50.")]
    [ProducesResponseType<PaginaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresDto>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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
