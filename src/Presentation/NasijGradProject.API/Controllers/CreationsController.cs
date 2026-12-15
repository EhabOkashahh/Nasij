using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Creations.Queries.GetPublicCreations;
using NasijGradProject.Application.Features.CustomerHome.Dtos;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/creations")]
[Authorize(Policy = "CustomerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CreationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CursorPageResponse<CreationCardDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(
        [FromQuery] string? cursor,
        [FromQuery] int? limit,
        [FromQuery] string? categoryId,
        CancellationToken ct)
    {
        var response = await sender.Send(new GetPublicCreationsQuery(cursor, limit, categoryId), ct);
        return Ok(response);
    }
}
