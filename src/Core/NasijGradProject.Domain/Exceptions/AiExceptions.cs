using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Domain.Exceptions;

public sealed class AiServiceUnavailableException(string? detail = null)
    : AppException(ErrorCodes.AiServiceUnavailable)
{
    public string? Detail { get; } = detail;
}

public sealed class AiTimeoutException()
    : AppException(ErrorCodes.AiTimeout);

/// <summary>The AI service rejected the request as invalid (upstream HTTP 400).</summary>
public sealed class AiBadRequestException(string? detail = null)
    : AppException(ErrorCodes.AiBadRequest)
{
    public string? Detail { get; } = detail;
}

/// <summary>The AI service could not find the referenced resource (upstream HTTP 404).</summary>
public sealed class AiNotFoundException(string? detail = null)
    : AppException(ErrorCodes.AiNotFound)
{
    public string? Detail { get; } = detail;
}

public sealed record AiValidationError(string Field, string Message);

public sealed class AiValidationException(IReadOnlyList<AiValidationError> errors)
    : Exception("The AI service rejected the request.")
{
    public IReadOnlyList<AiValidationError> Errors { get; } = errors;
}
