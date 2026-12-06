using System.Security.Claims;
using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Commands.AddDesignRevision;
using NasijGradProject.Application.Features.Designs.Commands.ArchiveDesign;
using NasijGradProject.Application.Features.Designs.Commands.CreateDesign;
using NasijGradProject.Application.Features.Designs.Commands.GenerateFabricEstimate;
using NasijGradProject.Application.Features.Designs.Commands.GenerateTechPack;
using NasijGradProject.Application.Features.Designs.Commands.UpdateDesign;
using NasijGradProject.Application.Features.Designs.Queries.GetDesign;
using NasijGradProject.Application.Features.Designs.Queries.GetDesignFabricEstimates;
using NasijGradProject.Application.Features.Designs.Queries.GetDesignRevision;
using NasijGradProject.Application.Features.Designs.Queries.GetDesignRevisions;
using NasijGradProject.Application.Features.Designs.Queries.GetDesigns;
using NasijGradProject.Application.Features.Designs.Queries.GetDesignTechPacks;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.API.Controllers;

/// <summary>
/// Designer-owned design projects. Every route is scoped to the id in the JWT;
/// a design belonging to another designer is reported as not found.
/// </summary>
[ApiController]
[Route("api/v1/designs")]
[Authorize(Policy = "DesignerOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DesignsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(DesignResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateDesignRequest request, CancellationToken ct)
    {
        var result = await sender.Send(
            new CreateDesignCommand(
                CurrentDesignerId(),
                request.Title,
                request.Description,
                ParseOptionalSpec(request.Spec),
                request.Notes,
                request.FrontPngUrl,
                request.FrontSvgUrl,
                request.BackPngUrl,
                request.BackSvgUrl,
                request.FrontEditorialFlatUrl,
                request.BackEditorialFlatUrl),
            ct);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<DesignResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] DesignStatus? status,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await sender.Send(
            new GetDesignsQuery(CurrentDesignerId(), search, status, pageIndex, pageSize),
            ct);

        return Ok(result);
    }

    [HttpGet("{designId:guid}")]
    [ProducesResponseType(typeof(DesignDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid designId, CancellationToken ct)
    {
        var result = await sender.Send(new GetDesignQuery(CurrentDesignerId(), designId), ct);
        return Ok(result);
    }

    [HttpPatch("{designId:guid}")]
    [ProducesResponseType(typeof(DesignResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid designId,
        [FromBody] UpdateDesignRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new UpdateDesignCommand(
                CurrentDesignerId(),
                designId,
                request.Title,
                request.Description,
                request.Status),
            ct);

        return Ok(result);
    }

    [HttpDelete("{designId:guid}")]
    [ProducesResponseType(typeof(DesignResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Archive(Guid designId, CancellationToken ct)
    {
        var result = await sender.Send(new ArchiveDesignCommand(CurrentDesignerId(), designId), ct);
        return Ok(result);
    }

    [HttpPost("{designId:guid}/revisions")]
    [ProducesResponseType(typeof(DesignRevisionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddRevision(
        Guid designId,
        [FromBody] AddDesignRevisionRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new AddDesignRevisionCommand(
                CurrentDesignerId(),
                designId,
                ParseRequiredSpec(request.Spec),
                request.Notes,
                request.Instruction,
                request.EngineUsed,
                request.FrontPngUrl,
                request.FrontSvgUrl,
                request.BackPngUrl,
                request.BackSvgUrl,
                request.FrontEditorialFlatUrl,
                request.BackEditorialFlatUrl),
            ct);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("{designId:guid}/revisions")]
    [ProducesResponseType(typeof(IReadOnlyList<DesignRevisionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListRevisions(Guid designId, CancellationToken ct)
    {
        var result = await sender.Send(new GetDesignRevisionsQuery(CurrentDesignerId(), designId), ct);
        return Ok(result);
    }

    [HttpGet("{designId:guid}/revisions/{revisionId:guid}")]
    [ProducesResponseType(typeof(DesignRevisionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRevision(Guid designId, Guid revisionId, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetDesignRevisionQuery(CurrentDesignerId(), designId, revisionId),
            ct);

        return Ok(result);
    }

    [HttpPost("{designId:guid}/revisions/{revisionId:guid}/tech-pack")]
    [ProducesResponseType(typeof(TechPackResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GenerateTechPack(
        Guid designId,
        Guid revisionId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] GenerateTechPackRequest? request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GenerateDesignTechPackCommand(
                CurrentDesignerId(),
                designId,
                revisionId,
                request?.EditorialFlatUrl),
            ct);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("{designId:guid}/tech-packs")]
    [ProducesResponseType(typeof(IReadOnlyList<TechPackResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListTechPacks(Guid designId, CancellationToken ct)
    {
        var result = await sender.Send(new GetDesignTechPacksQuery(CurrentDesignerId(), designId), ct);
        return Ok(result);
    }

    [HttpPost("{designId:guid}/revisions/{revisionId:guid}/fabric-estimate")]
    [ProducesResponseType(typeof(FabricEstimateResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GenerateFabricEstimate(
        Guid designId,
        Guid revisionId,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GenerateDesignFabricEstimateCommand(CurrentDesignerId(), designId, revisionId),
            ct);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("{designId:guid}/fabric-estimates")]
    [ProducesResponseType(typeof(IReadOnlyList<FabricEstimateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListFabricEstimates(Guid designId, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetDesignFabricEstimatesQuery(CurrentDesignerId(), designId),
            ct);

        return Ok(result);
    }

    private Guid CurrentDesignerId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
            throw new UnAuthorizedException(ErrorCodes.Unauthorized);

        return userId;
    }

    private static GarmentSpec? ParseOptionalSpec(JsonObject? spec) =>
        spec is null ? null : ParseSpec(spec, "spec");

    private static GarmentSpec ParseRequiredSpec(JsonObject? spec)
    {
        if (spec is null)
            throw new ValidationException(
                [new ValidationFailure("spec", "The design specification is required.")]);

        return ParseSpec(spec, "spec");
    }

    private static GarmentSpec ParseSpec(JsonObject spec, string field)
    {
        if (!AiJson.TryParseSpec(spec.ToJsonString(), out var parsed, out var error))
            throw new ValidationException([new ValidationFailure(field, error!)]);

        return parsed!;
    }
}
