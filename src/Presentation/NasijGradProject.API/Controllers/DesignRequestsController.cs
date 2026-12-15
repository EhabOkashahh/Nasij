using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Requests;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/design-requests")]
[Authorize(Policy = "CustomerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DesignRequestsController(ISender sender) : JourneyControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<DesignRequestSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new ListRequestsQuery(CurrentUserId(), pageIndex, pageSize), ct));

    [HttpGet("{requestId:guid}")]
    [ProducesResponseType(typeof(DesignRequestDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid requestId, CancellationToken ct) =>
        Ok(await sender.Send(new GetRequestQuery(CurrentUserId(), requestId), ct));

    [HttpGet("{requestId:guid}/events")]
    [ProducesResponseType(typeof(IReadOnlyList<RequestEventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Events(Guid requestId, CancellationToken ct) =>
        Ok(await sender.Send(new GetRequestEventsQuery(CurrentUserId(), requestId), ct));

    [HttpPost("{requestId:guid}/cancel")]
    [ProducesResponseType(typeof(DesignRequestDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid requestId, CancellationToken ct) =>
        Ok(await sender.Send(new CancelRequestCommand(CurrentUserId(), requestId), ct));
}
