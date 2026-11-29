using Application.DTOs;
using Application.Exceptions;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace API.Middlewares;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> log,
    IOptions<JsonOptions> json)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, body) = Map(ex);
            if (status == StatusCodes.Status500InternalServerError)
                log.LogError(ex, "Unhandled error on {Method} {Path}", context.Request.Method, context.Request.Path);

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsJsonAsync(body, body.GetType(), json.Value.SerializerOptions, context.RequestAborted);
        }
    }

    private static (int Status, object Body) Map(Exception ex) => ex switch
    {
        ValidationException v => (StatusCodes.Status400BadRequest, new ErrorsResponse(v.Errors)),
        NotFoundException n => (StatusCodes.Status404NotFound, new MessageResponse($"No existe el {n.Resource} en la ruta del usuario.")),
        DoesNotFitException d => (StatusCodes.Status409Conflict, new DoesNotFitResponse(ContractValues.DoesNotFit, d.RemainingLiters)),
        InvalidCredentialsException => (StatusCodes.Status401Unauthorized, new MessageResponse("Usuario o contraseña incorrectos.")),
        _ => (StatusCodes.Status500InternalServerError, new MessageResponse("Ocurrió un error inesperado. Intente de nuevo.")),
    };
}
