using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Ai.Queries.DownloadMedia;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/ai/download")]
[Authorize(Policy = "DesignerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AiDownloadController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Downloads a generated AI asset as an attachment. The format is determined by
    /// the path the AI returned: a <c>.png</c> path downloads the PNG, a <c>.svg</c>
    /// path downloads the SVG. Only generated assets under <c>outputs/</c> are
    /// allowed, subject to the same size and content-type checks as the inline media proxy.
    /// </summary>
    [HttpGet("{**path}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> Download(string path, CancellationToken ct)
    {
        var query = Request.QueryString.HasValue
            ? Request.QueryString.Value![1..]
            : null;

        var result = await sender.Send(new DownloadMediaQuery(path, query), ct);

        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return File(result.Content, result.ContentType, result.FileName);
    }
}
