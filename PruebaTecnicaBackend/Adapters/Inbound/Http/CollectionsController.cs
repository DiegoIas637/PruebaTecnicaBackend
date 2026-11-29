using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnicaBackend.Adapters.Inbound.Http.Security;
using PruebaTecnicaBackend.Application.Ports.Inbound;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Inbound.Http;

[ApiController]
[Authorize]
[Produces("application/json")]
[Tags("Recolecciones")]
[Route("api/v1/viajes/{viaje}/recolecciones")]
public sealed class CollectionsController(IRegisterCollection register, IListCollections list) : ControllerBase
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
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<DoesNotFitResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromRoute(Name = "viaje")] string tripId, [FromBody] RegisterCollectionRequest request, CancellationToken ct)
    {
        var result = await register.ExecuteAsync(new RegisterCollectionCommand(
            tripId, CurrentUser(), request.Tank, request.HeightCm, request.TemperatureC,
            request.Antibiotic, request.MeasurementEnd, request.RecordedAt), ct);

        switch (result)
        {
            case RegisterCollectionResult.Created created:
                if (created.IsReplay)
                    Response.Headers["Idempotent-Replay"] = "true";
                return StatusCode(StatusCodes.Status201Created, CollectionResponse.From(created.Collection));
            case RegisterCollectionResult.Invalid invalid:
                return BadRequest(ErrorsResponse.From(invalid.Errors));
            case RegisterCollectionResult.DoesNotFit doesNotFit:
                return Conflict(new DoesNotFitResponse("NO_CABE", doesNotFit.RemainingLiters));
            case RegisterCollectionResult.NotFound:
                return NotFound();
            default:
                throw new InvalidOperationException("Unexpected result.");
        }
    }

    [HttpGet]
    [EndpointSummary("Lista las recolecciones del viaje con su carga")]
    [EndpointDescription("Paginado y filtrable por estado (RECOLECTADA | NO_RECOLECTADA). Tamaño máximo 50.")]
    [ProducesResponseType<CollectionPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorsResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(
        [FromRoute(Name = "viaje")] string tripId,
        [FromQuery(Name = "estado")] string? status,
        [FromQuery(Name = "pagina")] int? page,
        [FromQuery(Name = "tamano")] int? pageSize,
        CancellationToken ct)
    {
        CollectionStatus? parsedStatus = null;
        if (!string.IsNullOrEmpty(status))
        {
            if (!ContractEnums.TryParse<CollectionStatus>(status, out var value))
                return BadRequest(ErrorsResponse.From(
                    [new FieldError(ContractFields.Status, "El estado debe ser RECOLECTADA o NO_RECOLECTADA.")]));
            parsedStatus = value;
        }

        var result = await list.ExecuteAsync(new ListCollectionsQuery(tripId, CurrentUser(), parsedStatus, page, pageSize), ct);

        return result switch
        {
            ListCollectionsResult.Ok ok => Ok(new CollectionPageResponse(
                TripLoadResponse.From(ok.View), ok.Items.Select(CollectionResponse.From).ToList(),
                ok.Page, ok.PageSize, ok.Total, ok.CalculatedAt)),
            ListCollectionsResult.Invalid invalid => BadRequest(ErrorsResponse.From(invalid.Errors)),
            _ => NotFound(),
        };
    }

    private SessionUser CurrentUser() => new(
        User.FindFirstValue(ClaimTypes.Name) ?? "",
        User.FindFirstValue(ClaimTypes.Role) ?? "",
        User.FindFirstValue(SessionClaims.Route) ?? "");
}
