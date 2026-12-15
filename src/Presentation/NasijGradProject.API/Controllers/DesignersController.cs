using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Discovery;

namespace NasijGradProject.API.Controllers;

/// <summary>Read-only designer discovery. Requires a signed-in user; identity is not used for filtering.</summary>
[ApiController]
[Route("api/v1/designers")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DesignersController(ISender sender) : JourneyControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<DesignerSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search(
        [FromQuery] string? search,
        [FromQuery] string? specialization,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new GetDesignersQuery(search, specialization, pageIndex, pageSize), ct));

    [HttpGet("{designerId:guid}")]
    [ProducesResponseType(typeof(DesignerSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid designerId, CancellationToken ct) =>
        Ok(await sender.Send(new GetDesignerProfileQuery(designerId), ct));

    [HttpGet("{designerId:guid}/portfolio")]
    [ProducesResponseType(typeof(PaginatedResponse<PortfolioItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Portfolio(
        Guid designerId,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new GetDesignerPortfolioQuery(designerId, pageIndex, pageSize), ct));

    [HttpGet("{designerId:guid}/reviews")]
    [ProducesResponseType(typeof(PaginatedResponse<DesignerReviewResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reviews(
        Guid designerId,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new GetDesignerReviewsQuery(designerId, pageIndex, pageSize), ct));

    [HttpGet("{designerId:guid}/design-options")]
    [ProducesResponseType(typeof(DesignOptionsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DesignOptions(Guid designerId, CancellationToken ct) =>
        Ok(await sender.Send(new GetDesignOptionsQuery(designerId, Locale), ct));
}
