using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.DesignerRequests;

namespace NasijGradProject.API.Controllers;

/// <summary>Designer inbox. A designer reads only requests assigned to their own profile.</summary>
[ApiController]
[Route("api/v1/designer/design-requests")]
[Authorize(Policy = "DesignerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DesignerRequestsController(ISender sender) : JourneyControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<DesignerRequestSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new ListDesignerRequestsQuery(CurrentUserId(), status, pageIndex, pageSize), ct));

    [HttpGet("{requestId:guid}")]
    [ProducesResponseType(typeof(DesignerRequestDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid requestId, CancellationToken ct) =>
        Ok(await sender.Send(new GetDesignerRequestQuery(CurrentUserId(), requestId), ct));

    [HttpPost("{requestId:guid}/events")]
    [ProducesResponseType(typeof(RequestEventResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordEvent(
        Guid requestId,
        [FromBody] DesignerTransitionRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(new RecordDesignerEventCommand(CurrentUserId(), requestId, request), ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
