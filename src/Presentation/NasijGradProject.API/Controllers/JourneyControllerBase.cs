using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.API.Controllers;

/// <summary>Shared helpers for journey controllers. Identity always comes from the token.</summary>
public abstract class JourneyControllerBase : ControllerBase
{
    protected Guid CurrentUserId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
            throw new UnAuthorizedException(ErrorCodes.Unauthorized);

        return userId;
    }

    protected string? Locale => Request.Headers["x-locale"].FirstOrDefault();

    protected string? IfMatch => Request.Headers.IfMatch.FirstOrDefault();

    protected string? IdempotencyKey => Request.Headers["Idempotency-Key"].FirstOrDefault();
}
