namespace NasijGradProject.Application.Common.Models.Ai;

public sealed record ImageToSketchInput(
    AiFile Image,
    AiFile? BackImage,
    AiFile? DetailImage,
    string? Notes,
    bool RemoveBackground,
    string? Prompt,
    string? OutputStyle,
    string? Style,
    string? Mode,
    string? AspectRatio);

/// <summary>
/// Stage 02 input. A spec is optional for a direct rough-sketch upload, and an
/// instruction is optional in that mode too. Either a spec+instruction (surgical
/// delta) or a direct upload (front file / current front png / source front url)
/// must be supplied.
/// </summary>
public sealed record SketchToSketchInput(
    GarmentSpec? Spec,
    string? Instruction,
    AiFile? FrontFile,
    AiFile? BackFile,
    AiFile? CurrentFrontPng,
    AiFile? CurrentBackPng,
    AiFile? RefImage,
    string? SourceFrontUrl,
    string? SourceBackUrl,
    bool AutoRender,
    string? Views,
    AiFile? Overlay);

public sealed record RecalculateSizeInput(
    GarmentSpec Spec,
    string GlobalSize,
    string? SizeSystem);

/// <summary>Wrapper required by <c>POST /api/spec/recalculate-size</c>.</summary>
public sealed class RecalculateSizeRequest
{
    public GarmentSpec Spec { get; set; } = new();
    public string GlobalSize { get; set; } = string.Empty;
    public string? SizeSystem { get; set; }
}

public sealed record TechPackInput(
    GarmentSpec Spec,
    string? EditorialFlatUrl);

public sealed record RenderBottomInput(
    GarmentSpec BottomSpec,
    AiFile? Image,
    string? Notes);

public sealed record MashupToSketchInput(
    IReadOnlyList<AiFile> Images,
    string? DesignBrief);

public sealed record ExportCadSvgInput(
    string? FrontImageUrl,
    string? BackImageUrl,
    string? ImageUrl,
    string? CombinedImageUrl,
    string View,
    string? OutputStyle,
    string? JobId);

public sealed record EditorialFlatInput(
    GarmentSpec Spec,
    string? Instruction,
    string? BaseImageUrl);

public sealed record UploadArtworkInput(
    AiFile Image,
    string? Name,
    string? Zone,
    string? Technique,
    double? WidthCm,
    double? HeightCm,
    double? OffsetFromNeckCm,
    int? ColorCount,
    bool? RemoveBg);

/// <summary>
/// Tool 03 input. The spec is optional; the pattern options have the same defaults
/// the upstream docs use (M, 1 cm seams, 2.5 cm hem, 150 cm fabric, AI on).
/// </summary>
public sealed record GeneratePatternInput(
    GarmentSpec? Spec,
    string? FrontImageUrl,
    string? BackImageUrl,
    IReadOnlyList<string> Sizes,
    string BaseSize,
    double SeamAllowanceCm,
    double HemAllowanceCm,
    double FabricWidthCm,
    bool UseAi,
    string? StyleName);

public sealed record UpdateArtworkPositionInput(
    GarmentSpec Spec,
    string ArtworkId,
    double XPct,
    double YPct,
    double? WidthCm,
    double? HeightCm,
    double? OffsetFromNeckCm);
