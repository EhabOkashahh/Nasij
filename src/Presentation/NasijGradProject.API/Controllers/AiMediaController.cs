using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Ai.Queries.GetMedia;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/ai/media")]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AiMediaController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Public read proxy for generated assets. The AI tools themselves stay
    /// Designer-only; only their generated photos/SVGs are readable here so the
    /// frontend can keep using plain <c>&lt;img src&gt;</c>. Upstream URLs are
    /// ephemeral (<c>/outputs/...</c> on the Render host), so responses are
    /// rewritten to this route and streamed back with a path, size and
    /// content-type allowlist.
    /// </summary>
    [HttpGet("{**path}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GetMedia(string path, CancellationToken ct)
    {
        var query = Request.QueryString.HasValue
            ? Request.QueryString.Value![1..]
            : null;

        var result = await sender.Send(new GetMediaQuery(path, query), ct);

        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return File(result.Content, result.ContentType);
    }
}
