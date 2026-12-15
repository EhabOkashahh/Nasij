using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Media;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/attachments")]
[Authorize(Policy = "CustomerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AttachmentsController(ISender sender) : JourneyControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting(JourneyRateLimitPolicies.Attachments)]
    [ProducesResponseType(typeof(AttachmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Upload([FromForm] AttachmentUploadForm form, CancellationToken ct)
    {
        if (form.File is null)
            throw new ValidationException([new ValidationFailure("file", "The file is required.")]);

        await using var stream = form.File.OpenReadStream();
        var result = await sender.Send(
            new UploadAttachmentCommand(CurrentUserId(), stream, form.File.FileName, form.Purpose, form.AudioConsent),
            ct);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("{attachmentId:guid}")]
    [ProducesResponseType(typeof(AttachmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid attachmentId, CancellationToken ct) =>
        Ok(await sender.Send(new GetAttachmentQuery(CurrentUserId(), attachmentId), ct));

    [HttpDelete("{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid attachmentId, CancellationToken ct)
    {
        await sender.Send(new DeleteAttachmentCommand(CurrentUserId(), attachmentId), ct);
        return NoContent();
    }

    /// <summary>Target of the short-lived signed URL. The signature and the expiry are checked, not a token.</summary>
    [HttpGet("{attachmentId:guid}/content")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Content(
        Guid attachmentId,
        [FromQuery] long exp,
        [FromQuery] string? sig,
        CancellationToken ct)
    {
        var content = await sender.Send(new GetAttachmentContentQuery(attachmentId, exp, sig), ct);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, max-age=60";
        return File(content.Content, content.ContentType);
    }
}
