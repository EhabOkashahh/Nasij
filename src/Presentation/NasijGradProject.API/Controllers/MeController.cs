using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Measurements;
using NasijGradProject.Application.Features.Journey.Media;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/me")]
[Authorize(Policy = "CustomerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MeController(ISender sender) : JourneyControllerBase
{
    [HttpGet("measurements")]
    [ProducesResponseType(typeof(MeasurementProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMeasurements(CancellationToken ct) =>
        Ok(await sender.Send(new GetMeasurementsQuery(CurrentUserId()), ct));

    [HttpPut("measurements")]
    [ProducesResponseType(typeof(MeasurementProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveMeasurements(
        [FromBody] MeasurementProfileRequest request,
        CancellationToken ct) =>
        Ok(await sender.Send(new SaveMeasurementsCommand(CurrentUserId(), request), ct));

    [HttpDelete("measurements")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteMeasurements(CancellationToken ct)
    {
        await sender.Send(new DeleteMeasurementsCommand(CurrentUserId()), ct);
        return NoContent();
    }

    [HttpGet("inspirations")]
    [ProducesResponseType(typeof(PaginatedResponse<AttachmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Inspirations(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new GetMyInspirationsQuery(CurrentUserId(), pageIndex, pageSize), ct));
}
