using System.Text.Json;

namespace NasijGradProject.Application.Common.Models.Journey;

// ---- Discovery ----

public sealed record DesignerSummaryResponse(
    Guid DesignerId,
    string Name,
    string Specialization,
    string? Bio,
    int ExperienceYears,
    IReadOnlyList<string> AvailableGarments);

public sealed record PortfolioItemResponse(
    Guid Id,
    string ItemNumber,
    string Title,
    string? Description,
    string? FilePath,
    DateTime CreatedAtUtc);

public sealed record DesignerReviewResponse(
    Guid Id,
    Guid DesignId,
    string ReviewType,
    string Decision,
    string? Comments,
    string? RequestedChanges,
    DateTime CreatedAtUtc);

public sealed record DesignOptionItem(string Key, string Name);

public sealed record GarmentMeasurementRuleResponse(IReadOnlyList<string> Required, bool ApprovalRequired);

public sealed record MeasurementRulesResponse(
    IReadOnlyList<string> Units,
    IReadOnlyDictionary<string, GarmentMeasurementRuleResponse> Garments);

public sealed record DesignOptionsResponse(
    Guid DesignerId,
    string Locale,
    IReadOnlyList<DesignOptionItem> Garments,
    IReadOnlyDictionary<string, IReadOnlyList<DesignOptionItem>> Styles,
    IReadOnlyList<DesignOptionItem> Colors,
    IReadOnlyList<DesignOptionItem> Fits,
    IReadOnlyList<DesignOptionItem> Materials,
    IReadOnlyDictionary<string, IReadOnlyList<DesignOptionItem>> Details,
    IReadOnlyList<DesignOptionItem> Extras,
    IReadOnlyList<string> Sizes,
    MeasurementRulesResponse MeasurementRules);

// ---- Sizing ----

public sealed record MeasurementProfileResponse(
    string Method,
    string? Unit,
    string? Garment,
    decimal? Chest,
    decimal? Waist,
    decimal? Shoulder,
    decimal? Arm,
    decimal? Hips,
    decimal? Height,
    DateTime UpdatedAtUtc);

public sealed record MeasurementProfileRequest(
    string? Method,
    string? Unit,
    string? Garment,
    decimal? Chest,
    decimal? Waist,
    decimal? Shoulder,
    decimal? Arm,
    decimal? Hips,
    decimal? Height);

// ---- Media ----

public sealed record AttachmentResponse(
    Guid Id,
    string Purpose,
    string Status,
    string ContentType,
    long SizeBytes,
    string? OriginalFileName,
    string Url,
    DateTime UrlExpiresAtUtc);

public sealed record AttachmentUploadForm
{
    public Microsoft.AspNetCore.Http.IFormFile? File { get; set; }
    public string? Purpose { get; set; }
    public bool AudioConsent { get; set; }
}

// ---- Drafts ----

public sealed record DraftResponse(
    Guid DraftId,
    string? CurrentStep,
    string Status,
    int Version,
    JsonElement? Brief,
    DateTime? SubmittedAtUtc,
    Guid? RequestId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record DraftSummaryResponse(
    Guid DraftId,
    string? CurrentStep,
    string Status,
    int Version,
    DateTime UpdatedAtUtc);

public sealed record SubmitResponse(
    Guid RequestId,
    string Status,
    DateTime SubmittedAtUtc,
    Guid DraftId);

// ---- Tracking + designer ----

public sealed record RequestEventResponse(
    Guid Id,
    string ActorRole,
    Guid ActorId,
    string FromStatus,
    string ToStatus,
    string? Note,
    DateTime CreatedAtUtc);

public sealed record DesignRequestSummaryResponse(
    Guid RequestId,
    Guid DesignerId,
    string? Garment,
    string Status,
    DateOnly? DeadlineDate,
    int? BudgetPiasters,
    DateTime CreatedAtUtc);

public sealed record DesignRequestDetailResponse(
    Guid RequestId,
    Guid DraftId,
    Guid DesignerId,
    string Status,
    JsonElement Brief,
    JsonElement? MeasurementSnapshot,
    DateOnly? DeadlineDate,
    int? BudgetPiasters,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record DesignerRequestSummaryResponse(
    Guid RequestId,
    string Status,
    string? Garment,
    DateOnly? DeadlineDate,
    int? BudgetPiasters,
    DateTime CreatedAtUtc);

public sealed record DesignerRequestDetailResponse(
    Guid RequestId,
    string Status,
    JsonElement Brief,
    JsonElement? MeasurementSnapshot,
    DateOnly? DeadlineDate,
    int? BudgetPiasters,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record DesignerTransitionRequest(string? Transition, string? Note);
