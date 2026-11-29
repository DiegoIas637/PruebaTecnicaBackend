using Application.DTOs;

namespace Application.Exceptions;

public abstract class BusinessException(string message) : Exception(message);

public sealed class ValidationException(IReadOnlyList<FieldError> errors)
    : BusinessException("The request has invalid fields.")
{
    public IReadOnlyList<FieldError> Errors { get; } = errors;

    public ValidationException(string field, string message) : this([new FieldError(field, message)]) { }
}

public sealed class NotFoundException(string resource)
    : BusinessException($"The {resource} was not found.")
{
    public string Resource { get; } = resource;
}

public sealed class DoesNotFitException(int remainingLiters)
    : BusinessException("The collection does not fit in the tanker truck.")
{
    public int RemainingLiters { get; } = remainingLiters;
}

public sealed class InvalidCredentialsException()
    : BusinessException("Invalid username or password.");
