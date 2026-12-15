using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Drafts;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/design-drafts")]
[Authorize(Policy = "CustomerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DesignDraftsController(ISender sender) : JourneyControllerBase
{
    [HttpPost]
    [EnableRateLimiting(JourneyRateLimitPolicies.DraftWrites)]
    [ProducesResponseType(typeof(DraftResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JsonObject? body,
        CancellationToken ct)
    {
        string? step = null;
        if (body is not null && body.TryGetPropertyValue("currentStep", out var node) && node is not null)
        {
            step = node is JsonValue value && value.TryGetValue<string>(out var text)
                ? text
                : throw new ValidationException([new ValidationFailure("currentStep", "currentStep must be a string.")]);
        }

        var result = await sender.Send(new CreateDraftCommand(CurrentUserId(), step), ct);
        Response.Headers.ETag = $"\"{result.Version}\"";
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<DraftSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new ListDraftsQuery(CurrentUserId(), pageIndex, pageSize), ct));

    [HttpGet("{draftId:guid}")]
    [ProducesResponseType(typeof(DraftResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid draftId, CancellationToken ct)
    {
        var result = await sender.Send(new GetDraftQuery(CurrentUserId(), draftId), ct);
        Response.Headers.ETag = $"\"{result.Version}\"";
        return Ok(result);
    }

    [HttpPut("{draftId:guid}")]
    [EnableRateLimiting(JourneyRateLimitPolicies.DraftWrites)]
    [ProducesResponseType(typeof(DraftResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Replace(
        Guid draftId,
        [FromBody] JsonObject body,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new ReplaceDraftCommand(CurrentUserId(), draftId, IfMatch, IdempotencyKey, body), ct);
        Response.Headers.ETag = $"\"{result.Version}\"";
        return Ok(result);
    }

    [HttpDelete("{draftId:guid}")]
    [EnableRateLimiting(JourneyRateLimitPolicies.DraftWrites)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid draftId, CancellationToken ct)
    {
        await sender.Send(new DeleteDraftCommand(CurrentUserId(), draftId), ct);
        return NoContent();
    }

    [HttpPost("{draftId:guid}/submit")]
    [EnableRateLimiting(JourneyRateLimitPolicies.DraftSubmit)]
    [ProducesResponseType(typeof(SubmitResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(Guid draftId, CancellationToken ct)
    {
        var result = await sender.Send(new SubmitDraftCommand(CurrentUserId(), draftId, IdempotencyKey), ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
