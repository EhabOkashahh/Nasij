using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.API.Contracts;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Features.Ai.Commands.EditorialFlat;
using NasijGradProject.Application.Features.Ai.Commands.EstimateFabric;
using NasijGradProject.Application.Features.Ai.Commands.ExportCadSvg;
using NasijGradProject.Application.Features.Ai.Commands.GeneratePattern;
using NasijGradProject.Application.Features.Ai.Commands.GenerateTechPack;
using NasijGradProject.Application.Features.Ai.Commands.ImageToSketch;
using NasijGradProject.Application.Features.Ai.Commands.MashupToSketch;
using NasijGradProject.Application.Features.Ai.Commands.RecalculateSize;
using NasijGradProject.Application.Features.Ai.Commands.RenderBottom;
using NasijGradProject.Application.Features.Ai.Commands.RenderSpec;
using NasijGradProject.Application.Features.Ai.Commands.SketchToSketch;
using NasijGradProject.Application.Features.Ai.Commands.UpdateArtworkPosition;
using NasijGradProject.Application.Features.Ai.Commands.UploadArtwork;

namespace NasijGradProject.API.Controllers;

[ApiController]
[Route("api/v1/ai")]
[Authorize(Policy = "DesignerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AiController(ISender sender) : ControllerBase
{
    private const long MaxUploadBytes = 32L * 1024 * 1024;
    private const long MaxMashupBytes = 48L * 1024 * 1024;

    [HttpPost("image-to-sketch")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> ImageToSketch([FromForm] ImageToSketchForm form, CancellationToken ct)
    {
        var backImage = form.ResolveBackImage();
        var detailImage = form.ResolveDetailImage();

        await using var image = form.Image.OpenReadStream();
        await using var back = backImage?.OpenReadStream();
        await using var detail = detailImage?.OpenReadStream();

        var result = await sender.Send(
            new ImageToSketchCommand(
                new AiFile(image, form.Image.FileName, form.Image.ContentType, form.Image.Length),
                ToAiFile(back, backImage),
                ToAiFile(detail, detailImage),
                form.Notes,
                form.ResolveRemoveBackground(),
                form.ResolvePrompt(),
                form.ResolveOutputStyle(),
                form.ResolveStyle(),
                form.ResolveMode(),
                form.ResolveAspectRatio()),
            ct);

        return Ok(result);
    }

    [HttpPost("sketch-to-sketch")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> SketchToSketchForm([FromForm] SketchToSketchForm form, CancellationToken ct)
    {
        var specJson = await ResolveSketchSpecAsync(form, ct);
        var frontFile = form.ResolveFrontFile();
        var backFile = form.ResolveBackFile();
        var currentFront = form.ResolveCurrentFrontPng();
        var currentBack = form.ResolveCurrentBackPng();
        var refImage = form.ResolveRefImage();
        var overlay = form.ResolveOverlay();

        await using var front = frontFile?.OpenReadStream();
        await using var back = backFile?.OpenReadStream();
        await using var currentFrontStream = currentFront?.OpenReadStream();
        await using var currentBackStream = currentBack?.OpenReadStream();
        await using var reference = refImage?.OpenReadStream();
        await using var overlayStream = overlay?.OpenReadStream();

        var result = await sender.Send(
            new SketchToSketchCommand(
                string.IsNullOrWhiteSpace(specJson) ? null : specJson,
                form.ResolveInstruction(),
                ToAiFile(front, frontFile),
                ToAiFile(back, backFile),
                ToAiFile(currentFrontStream, currentFront),
                ToAiFile(currentBackStream, currentBack),
                ToAiFile(reference, refImage),
                form.ResolveSourceFrontUrl(),
                form.ResolveSourceBackUrl(),
                form.ResolveAutoRender(),
                form.ResolveViews(),
                ToAiFile(overlayStream, overlay)),
            ct);

        return Ok(result);
    }

    [HttpPost("sketch-to-sketch")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> SketchToSketchJson([FromBody] JsonObject body, CancellationToken ct)
    {
        var result = await sender.Send(
            new SketchToSketchCommand(
                AiJsonBody.Spec(body, "spec", "specJson", "spec_json", "garmentSpec", "garment_spec"),
                AiJsonBody.String(body, "instruction", "editPrompt", "edit_prompt"),
                null,
                null,
                null,
                null,
                null,
                AiJsonBody.String(body,
                    "sourceFrontUrl", "source_front_url",
                    "frontImageUrl", "front_image_url",
                    "baseImageUrl", "base_image_url"),
                AiJsonBody.String(body,
                    "sourceBackUrl", "source_back_url",
                    "backImageUrl", "back_image_url",
                    "baseBackImageUrl", "base_back_image_url"),
                AiJsonBody.Bool(body, "autoRender", "auto_render") ?? true,
                AiJsonBody.String(body, "views"),
                // The rough-sketch overlay is a file, so it is only accepted as multipart.
                null),
            ct);

        return Ok(result);
    }

    [HttpPost("recalculate-size")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> RecalculateSize([FromBody] RecalculateSizeApiRequest request, CancellationToken ct)
    {
        var result = await sender.Send(
            new RecalculateSizeCommand(request.Spec, request.GlobalSize, request.SizeSystem),
            ct);

        return Ok(result);
    }

    [HttpPost("render")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> Render([FromBody] GarmentSpec spec, CancellationToken ct)
    {
        var result = await sender.Send(new RenderSpecCommand(spec), ct);
        return Ok(result);
    }

    [HttpPost("tech-pack")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GenerateTechPack([FromBody] JsonObject body, CancellationToken ct)
    {
        // Accept both a bare GarmentSpec and { spec, editorialFlatUrl }.
        var specJson = AiJsonBody.Spec(body, "spec", "garmentSpec", "garment_spec")
                       ?? body.ToJsonString();
        var spec = ParseSpecOrThrow(specJson, "spec");

        var editorialFlatUrl = AiJsonBody.String(body, "editorialFlatUrl", "editorial_flat_url");

        var result = await sender.Send(new GenerateTechPackCommand(spec, editorialFlatUrl), ct);
        return Ok(result);
    }

    [HttpPost("generate-pattern")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GeneratePattern([FromBody] JsonObject body, CancellationToken ct)
    {
        // The spec is optional here: Tool 03 can also work from the image URLs alone.
        var specJson = AiJsonBody.Spec(body, "spec", "garmentSpec", "garment_spec");
        var spec = string.IsNullOrWhiteSpace(specJson) ? null : ParseSpecOrThrow(specJson, "spec");

        var result = await sender.Send(
            new GeneratePatternCommand(
                spec,
                AiJsonBody.String(body, "frontImageUrl", "front_image_url"),
                AiJsonBody.String(body, "backImageUrl", "back_image_url"),
                AiJsonBody.StringList(body, "sizes"),
                (AiJsonBody.String(body, "baseSize", "base_size") ?? "M").Trim(),
                AiJsonBody.Double(body, "seamAllowanceCm", "seam_allowance_cm") ?? 1,
                AiJsonBody.Double(body, "hemAllowanceCm", "hem_allowance_cm") ?? 2.5,
                AiJsonBody.Double(body, "fabricWidthCm", "fabric_width_cm") ?? 150,
                AiJsonBody.Bool(body, "useAi", "use_ai") ?? true,
                AiJsonBody.String(body, "styleName", "style_name")),
            ct);

        return Ok(result);
    }

    [HttpPost("fabric-estimate")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> EstimateFabric([FromBody] GarmentSpec spec, CancellationToken ct)
    {
        var result = await sender.Send(new EstimateFabricCommand(spec), ct);
        return Ok(result);
    }

    [HttpPost("render-bottom")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> RenderBottom([FromForm] RenderBottomForm form, CancellationToken ct)
    {
        await using var image = form.Image?.OpenReadStream();

        var result = await sender.Send(
            new RenderBottomCommand(
                form.ResolveBottomSpec(),
                ToAiFile(image, form.Image),
                form.Notes),
            ct);

        return Ok(result);
    }

    [HttpPost("mashup-to-sketch")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxMashupBytes)]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> MashupToSketch([FromForm] MashupToSketchForm form, CancellationToken ct)
    {
        var streams = form.Images.Select(image => image.OpenReadStream()).ToList();
        try
        {
            var files = form.Images
                .Select((image, index) => new AiFile(
                    streams[index],
                    image.FileName,
                    image.ContentType,
                    image.Length))
                .ToList();

            var result = await sender.Send(
                new MashupToSketchCommand(files, form.ResolveDesignBrief()),
                ct);

            return Ok(result);
        }
        finally
        {
            foreach (var stream in streams)
                await stream.DisposeAsync();
        }
    }

    [HttpPost("export-cad-svg")]
    [Produces("image/svg+xml")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> ExportCadSvg([FromBody] JsonObject body, CancellationToken ct)
    {
        var result = await sender.Send(
            new ExportCadSvgCommand(
                AiJsonBody.String(body,
                    "frontImageUrl", "front_image_url",
                    "frontUrl", "front_url",
                    "sourceFrontUrl", "source_front_url",
                    "front"),
                AiJsonBody.String(body,
                    "backImageUrl", "back_image_url",
                    "backUrl", "back_url",
                    "sourceBackUrl", "source_back_url",
                    "back"),
                AiJsonBody.String(body,
                    "imageUrl", "image_url",
                    "image", "imageBase64", "image_base64"),
                AiJsonBody.String(body, "combinedImageUrl", "combined_image_url"),
                AiJsonBody.String(body, "view") ?? "front",
                AiJsonBody.String(body, "outputStyle", "output_style"),
                AiJsonBody.String(body, "jobId", "job_id")),
            ct);

        Response.Headers["X-CAD-Cache"] = result.CacheStatus ?? "miss";

        return File(
            result.Content,
            result.ContentType,
            result.FileName ?? "nasij_cad.svg");
    }

    [HttpPost("editorial-flat")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> EditorialFlat([FromBody] JsonObject body, CancellationToken ct)
    {
        // Accept both a bare GarmentSpec and { spec, instruction, baseImageUrl }.
        var specJson = AiJsonBody.Spec(body, "spec", "garmentSpec", "garment_spec")
                       ?? body.ToJsonString();
        var spec = ParseSpecOrThrow(specJson, "spec");

        var result = await sender.Send(
            new EditorialFlatCommand(
                spec,
                AiJsonBody.String(body, "instruction"),
                AiJsonBody.String(body, "baseImageUrl", "base_image_url")),
            ct);

        return Ok(result);
    }

    [HttpPost("upload-artwork")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> UploadArtwork([FromForm] UploadArtworkForm form, CancellationToken ct)
    {
        await using var image = form.Image.OpenReadStream();

        var result = await sender.Send(
            new UploadArtworkCommand(
                new AiFile(image, form.Image.FileName, form.Image.ContentType, form.Image.Length),
                form.Name,
                form.Zone,
                form.Technique,
                form.ResolveWidthCm(),
                form.ResolveHeightCm(),
                form.ResolveOffsetFromNeckCm(),
                form.ResolveColorCount(),
                form.ResolveRemoveBg()),
            ct);

        return Ok(result);
    }

    [HttpPost("update-artwork-position")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> UpdateArtworkPosition([FromBody] JsonObject body, CancellationToken ct)
    {
        var specJson = AiJsonBody.Spec(body, "spec", "garmentSpec", "garment_spec");
        var spec = ParseSpecOrThrow(specJson, "spec");

        var result = await sender.Send(
            new UpdateArtworkPositionCommand(
                spec,
                AiJsonBody.String(body, "artworkId", "artwork_id") ?? string.Empty,
                AiJsonBody.Double(body, "xPct", "x_pct") ?? 0,
                AiJsonBody.Double(body, "yPct", "y_pct") ?? 0,
                AiJsonBody.Double(body, "widthCm", "width_cm"),
                AiJsonBody.Double(body, "heightCm", "height_cm"),
                AiJsonBody.Double(body, "offsetFromNeckCm", "offset_from_neck_cm")),
            ct);

        return Ok(result);
    }

    /// <summary>
    /// Resolves the sketch-to-sketch spec from the bound text fields, from any raw
    /// form field (in case model binding missed an alias), or from an uploaded file.
    /// </summary>
    private async Task<string> ResolveSketchSpecAsync(SketchToSketchForm form, CancellationToken ct)
    {
        var spec = form.ResolveSpec();
        if (!string.IsNullOrWhiteSpace(spec) || !Request.HasFormContentType)
            return spec;

        var raw = Request.Form["spec"].FirstOrDefault()
                  ?? Request.Form["specJson"].FirstOrDefault()
                  ?? Request.Form["spec_json"].FirstOrDefault()
                  ?? Request.Form["garmentSpec"].FirstOrDefault()
                  ?? Request.Form["garment_spec"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(raw))
            return raw;

        var specFile = Request.Form.Files["spec"]
                       ?? Request.Form.Files["spec_file"]
                       ?? Request.Form.Files["specFile"]
                       ?? Request.Form.Files["spec_json"]
                       ?? Request.Form.Files["response"];

        if (specFile is not { Length: > 0 })
            return spec;

        using var reader = new StreamReader(specFile.OpenReadStream());
        return await reader.ReadToEndAsync(ct);
    }

    private static GarmentSpec ParseSpecOrThrow(string? specJson, string field)
    {
        if (!AiJson.TryParseSpec(specJson ?? string.Empty, out var spec, out var error))
            throw new ValidationException([new ValidationFailure(field, error!)]);

        return spec!;
    }

    private static AiFile? ToAiFile(Stream? stream, IFormFile? file) =>
        stream is null || file is null
            ? null
            : new AiFile(stream, file.FileName, file.ContentType, file.Length);
}
