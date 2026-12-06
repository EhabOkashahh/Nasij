using System.Text.Json.Nodes;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Common.Models.Designs;

public sealed record CreateDesignRequest(
    string Title,
    string? Description = null,
    JsonObject? Spec = null,
    string? Notes = null,
    string? FrontPngUrl = null,
    string? FrontSvgUrl = null,
    string? BackPngUrl = null,
    string? BackSvgUrl = null,
    string? FrontEditorialFlatUrl = null,
    string? BackEditorialFlatUrl = null);

public sealed record UpdateDesignRequest(
    string? Title = null,
    string? Description = null,
    DesignStatus? Status = null);

public sealed record AddDesignRevisionRequest(
    JsonObject Spec,
    string? Notes = null,
    string? Instruction = null,
    string? EngineUsed = null,
    string? FrontPngUrl = null,
    string? FrontSvgUrl = null,
    string? BackPngUrl = null,
    string? BackSvgUrl = null,
    string? FrontEditorialFlatUrl = null,
    string? BackEditorialFlatUrl = null);

public sealed record GenerateTechPackRequest(string? EditorialFlatUrl = null);

public sealed record DesignRevisionResponse(
    Guid Id,
    Guid DesignId,
    int RevisionNumber,
    GarmentSpec Spec,
    string? Notes,
    string? Instruction,
    string? EngineUsed,
    string? FrontPngUrl,
    string? FrontSvgUrl,
    string? BackPngUrl,
    string? BackSvgUrl,
    string? FrontEditorialFlatUrl,
    string? BackEditorialFlatUrl,
    DateTime CreatedAtUtc);

public sealed record DesignResponse(
    Guid Id,
    string Title,
    string? Description,
    DesignStatus Status,
    Guid? CurrentRevisionId,
    int RevisionCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    DesignRevisionResponse? CurrentRevision);

public sealed record DesignDetailResponse(
    Guid Id,
    string Title,
    string? Description,
    DesignStatus Status,
    Guid? CurrentRevisionId,
    int RevisionCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<DesignRevisionResponse> Revisions);

public sealed record TechPackResponse(
    Guid Id,
    Guid DesignId,
    Guid DesignRevisionId,
    string? StyleId,
    string Status,
    string? HtmlUrl,
    string? PdfUrl,
    string? SvgUrl,
    string? ImageUrl,
    JsonObject Response,
    DateTime CreatedAtUtc);

public sealed record FabricEstimateResponse(
    Guid Id,
    Guid DesignId,
    Guid DesignRevisionId,
    double NetMeters,
    double WastagePercent,
    double TotalMeters,
    double EstimatedWeightG,
    double? FabricWidthCm,
    double? FabricGsm,
    JsonObject Response,
    DateTime CreatedAtUtc);
