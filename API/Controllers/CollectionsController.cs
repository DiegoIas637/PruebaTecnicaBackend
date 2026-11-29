using Application.DTOs;
using Application.Interfaces;
using Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Authorize]
[Produces("application/json")]
[Tags("Recolecciones")]
[Route("api/v1/viajes/{viaje}/recolecciones")]
public sealed class CollectionsController(ICollectionService collections) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Collector)]
    [Consumes("application/json")]
    [EndpointSummary("Registra una recolección del viaje")]
    [EndpointDescription("Solo RECOLECTOR de la ruta del viaje. Un reintento con el mismo tanque y fin de medición devuelve la recolección existente.")]
    [ProducesResponseType<CollectionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorsResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<DoesNotFitResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromRoute(Name = "viaje")] string tripId, [FromBody] RegisterCollectionRequest request, CancellationToken ct)
    {
        var result = await collections.RegisterAsync(tripId, request, User.ToSessionUser(), ct);
        if (result.IsReplay)
            Response.Headers["Idempotent-Replay"] = "true";
        return StatusCode(StatusCodes.Status201Created, result.Collection);
    }

    [HttpGet]
    [EndpointSummary("Lista las recolecciones del viaje con su carga")]
    [EndpointDescription("Paginado y filtrable por estado (RECOLECTADA | NO_RECOLECTADA). Tamaño máximo 50.")]
    [ProducesResponseType<CollectionPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorsResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<CollectionPageResponse> List(
        [FromRoute(Name = "viaje")] string tripId,
        [FromQuery(Name = "estado")] string? status,
        [FromQuery(Name = "pagina")] int? page,
        [FromQuery(Name = "tamano")] int? pageSize,
        CancellationToken ct) =>
        await collections.ListAsync(tripId, new ListCollectionsQuery(status, page, pageSize), User.ToSessionUser(), ct);
}
