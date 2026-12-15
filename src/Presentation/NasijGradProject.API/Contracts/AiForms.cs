using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.API.Contracts;

/// <summary>
/// Form contracts mirror the documented camelCase names and accept the
/// upstream snake_case aliases as a fallback.
/// </summary>
public sealed class ImageToSketchForm
{
    public IFormFile Image { get; set; } = null!;
    public IFormFile? BackImage { get; set; }

    [FromForm(Name = "back_image")]
    public IFormFile? BackImageSnake { get; set; }

    public IFormFile? DetailImage { get; set; }

    [FromForm(Name = "detail_image")]
    public IFormFile? DetailImageSnake { get; set; }

    public string? Notes { get; set; }
    public string? Prompt { get; set; }

    public string? OutputStyle { get; set; }

    [FromForm(Name = "output_style")]
    public string? OutputStyleSnake { get; set; }

    public string? Style { get; set; }
    public string? Mode { get; set; }

    public string? AspectRatio { get; set; }

    [FromForm(Name = "aspect_ratio")]
    public string? AspectRatioSnake { get; set; }

    // Accepted for contract stability, but the handler forces this to false.
    public bool? RemoveBackground { get; set; }

    [FromForm(Name = "remove_background")]
    public bool? RemoveBackgroundSnake { get; set; }

    public IFormFile? ResolveBackImage() => BackImage ?? BackImageSnake;

    public IFormFile? ResolveDetailImage() => DetailImage ?? DetailImageSnake;

    public bool ResolveRemoveBackground() => RemoveBackground ?? RemoveBackgroundSnake ?? false;

    public string? ResolvePrompt() => Prompt;

    public string? ResolveOutputStyle() => Resolve(OutputStyle, OutputStyleSnake);

    public string? ResolveStyle() => Style;

    public string? ResolveMode() => Mode;

    public string? ResolveAspectRatio() => Resolve(AspectRatio, AspectRatioSnake);

    private static string? Resolve(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}

public sealed class SketchToSketchForm
{
    public string? Spec { get; set; }
    public string? SpecJson { get; set; }

    [FromForm(Name = "spec_json")]
    public string? SpecJsonSnake { get; set; }

    public string? GarmentSpec { get; set; }

    [FromForm(Name = "garment_spec")]
    public string? GarmentSpecSnake { get; set; }

    public string? Instruction { get; set; }

    [FromForm(Name = "edit_prompt")]
    public string? EditPrompt { get; set; }

    public string? Prompt { get; set; }

    public IFormFile? File { get; set; }

    [FromForm(Name = "front_file")]
    public IFormFile? FrontFile { get; set; }

    public IFormFile? BackFile { get; set; }

    [FromForm(Name = "back_file")]
    public IFormFile? BackFileSnake { get; set; }

    public IFormFile? CurrentFrontPng { get; set; }

    [FromForm(Name = "current_front_png")]
    public IFormFile? CurrentFrontPngSnake { get; set; }

    public IFormFile? CurrentBackPng { get; set; }

    [FromForm(Name = "current_back_png")]
    public IFormFile? CurrentBackPngSnake { get; set; }

    public IFormFile? RefImage { get; set; }

    [FromForm(Name = "ref_image")]
    public IFormFile? RefImageSnake { get; set; }

    public IFormFile? Overlay { get; set; }

    public string? SourceFrontUrl { get; set; }

    [FromForm(Name = "source_front_url")]
    public string? SourceFrontUrlSnake { get; set; }

    public string? FrontImageUrl { get; set; }

    [FromForm(Name = "front_image_url")]
    public string? FrontImageUrlSnake { get; set; }

    public string? BaseImageUrl { get; set; }

    [FromForm(Name = "base_image_url")]
    public string? BaseImageUrlSnake { get; set; }

    public string? SourceBackUrl { get; set; }

    [FromForm(Name = "source_back_url")]
    public string? SourceBackUrlSnake { get; set; }

    public string? BackImageUrl { get; set; }

    [FromForm(Name = "back_image_url")]
    public string? BackImageUrlSnake { get; set; }

    public string? BaseBackImageUrl { get; set; }

    [FromForm(Name = "base_back_image_url")]
    public string? BaseBackImageUrlSnake { get; set; }

    public bool? AutoRender { get; set; }

    [FromForm(Name = "auto_render")]
    public bool? AutoRenderSnake { get; set; }

    public string? Views { get; set; }

    public string ResolveSpec() => First(
        Spec, SpecJson, SpecJsonSnake, GarmentSpec, GarmentSpecSnake);

    public string? ResolveInstruction() => FirstNullable(Instruction, EditPrompt, Prompt);

    public string? ResolveViews() => FirstNullable(Views);

    public IFormFile? ResolveOverlay() => Overlay;

    public IFormFile? ResolveFrontFile() => File ?? FrontFile;

    public IFormFile? ResolveBackFile() => BackFile ?? BackFileSnake;

    public IFormFile? ResolveCurrentFrontPng() => CurrentFrontPng ?? CurrentFrontPngSnake;

    public IFormFile? ResolveCurrentBackPng() => CurrentBackPng ?? CurrentBackPngSnake;

    public IFormFile? ResolveRefImage() => RefImage ?? RefImageSnake;

    public string? ResolveSourceFrontUrl() => FirstNullable(
        SourceFrontUrl, SourceFrontUrlSnake,
        FrontImageUrl, FrontImageUrlSnake,
        BaseImageUrl, BaseImageUrlSnake);

    public string? ResolveSourceBackUrl() => FirstNullable(
        SourceBackUrl, SourceBackUrlSnake,
        BackImageUrl, BackImageUrlSnake,
        BaseBackImageUrl, BaseBackImageUrlSnake);

    public bool ResolveAutoRender() => AutoRender ?? AutoRenderSnake ?? true;

    private static string First(params string?[] values) => FirstNullable(values) ?? string.Empty;

    private static string? FirstNullable(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}

public sealed class RenderBottomForm
{
    public string? BottomSpecJson { get; set; }

    [FromForm(Name = "bottom_spec_json")]
    public string? BottomSpecJsonSnake { get; set; }

    public string? BottomSpec { get; set; }

    public IFormFile? Image { get; set; }
    public string? Notes { get; set; }

    public string ResolveBottomSpec() =>
        new[] { BottomSpecJson, BottomSpecJsonSnake, BottomSpec }
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
}

public sealed class MashupToSketchForm
{
    public List<IFormFile> Images { get; set; } = new();
    public string? DesignBrief { get; set; }

    [FromForm(Name = "design_brief")]
    public string? DesignBriefSnake { get; set; }

    public string? ResolveDesignBrief() =>
        !string.IsNullOrWhiteSpace(DesignBrief) ? DesignBrief : DesignBriefSnake;
}

public sealed class UploadArtworkForm
{
    public IFormFile Image { get; set; } = null!;
    public string? Name { get; set; }
    public string? Zone { get; set; }
    public string? Technique { get; set; }

    public double? WidthCm { get; set; }

    [FromForm(Name = "width_cm")]
    public double? WidthCmSnake { get; set; }

    public double? HeightCm { get; set; }

    [FromForm(Name = "height_cm")]
    public double? HeightCmSnake { get; set; }

    public double? OffsetFromNeckCm { get; set; }

    [FromForm(Name = "offset_from_neck_cm")]
    public double? OffsetFromNeckCmSnake { get; set; }

    public int? ColorCount { get; set; }

    [FromForm(Name = "color_count")]
    public int? ColorCountSnake { get; set; }

    public bool? RemoveBg { get; set; }

    [FromForm(Name = "remove_bg")]
    public bool? RemoveBgSnake { get; set; }

    public double? ResolveWidthCm() => WidthCm ?? WidthCmSnake;

    public double? ResolveHeightCm() => HeightCm ?? HeightCmSnake;

    public double? ResolveOffsetFromNeckCm() => OffsetFromNeckCm ?? OffsetFromNeckCmSnake;

    public int? ResolveColorCount() => ColorCount ?? ColorCountSnake;

    public bool? ResolveRemoveBg() => RemoveBg ?? RemoveBgSnake;
}

public sealed class RecalculateSizeApiRequest
{
    public GarmentSpec Spec { get; set; } = null!;
    public string GlobalSize { get; set; } = string.Empty;
    public string? SizeSystem { get; set; }
}

/// <summary>
/// Tool 03 JSON body. It mirrors the documented camelCase names, accepts the
/// upstream snake_case aliases, and falls back to the documented defaults.
/// </summary>
public sealed class GeneratePatternRequest
{
    /// <summary>Optional garment spec: a bare GarmentSpec or a whole image-to-sketch response.</summary>
    public JsonElement? Spec { get; set; }

    public JsonElement? GarmentSpec { get; set; }

    [JsonPropertyName("garment_spec")]
    public JsonElement? GarmentSpecSnake { get; set; }

    public string? FrontImageUrl { get; set; }

    [JsonPropertyName("front_image_url")]
    public string? FrontImageUrlSnake { get; set; }

    public string? BackImageUrl { get; set; }

    [JsonPropertyName("back_image_url")]
    public string? BackImageUrlSnake { get; set; }

    /// <summary>Size labels: a JSON array (["S","M","L"]) or a comma-separated string ("S,M,L").</summary>
    public JsonElement? Sizes { get; set; }

    public string? BaseSize { get; set; }

    [JsonPropertyName("base_size")]
    public string? BaseSizeSnake { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? SeamAllowanceCm { get; set; }

    [JsonPropertyName("seam_allowance_cm")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? SeamAllowanceCmSnake { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? HemAllowanceCm { get; set; }

    [JsonPropertyName("hem_allowance_cm")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? HemAllowanceCmSnake { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? FabricWidthCm { get; set; }

    [JsonPropertyName("fabric_width_cm")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public double? FabricWidthCmSnake { get; set; }

    public bool? UseAi { get; set; }

    [JsonPropertyName("use_ai")]
    public bool? UseAiSnake { get; set; }

    public string? StyleName { get; set; }

    [JsonPropertyName("style_name")]
    public string? StyleNameSnake { get; set; }

    public string? ResolveSpec() =>
        FirstNullable(Raw(Spec), Raw(GarmentSpec), Raw(GarmentSpecSnake));

    public string? ResolveFrontImageUrl() => FirstNullable(FrontImageUrl, FrontImageUrlSnake);

    public string? ResolveBackImageUrl() => FirstNullable(BackImageUrl, BackImageUrlSnake);

    public IReadOnlyList<string> ResolveSizes() => AiJsonBody.StringList(Sizes);

    public string ResolveBaseSize() =>
        FirstNullable(BaseSize, BaseSizeSnake)?.Trim() ?? "M";

    public double ResolveSeamAllowanceCm() => SeamAllowanceCm ?? SeamAllowanceCmSnake ?? 1;

    public double ResolveHemAllowanceCm() => HemAllowanceCm ?? HemAllowanceCmSnake ?? 2.5;

    public double ResolveFabricWidthCm() => FabricWidthCm ?? FabricWidthCmSnake ?? 150;

    public bool ResolveUseAi() => UseAi ?? UseAiSnake ?? true;

    public string? ResolveStyleName() => FirstNullable(StyleName, StyleNameSnake);

    private static string? Raw(JsonElement? element) => element?.ValueKind switch
    {
        null or JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.String => element.Value.GetString(),
        _ => element.Value.GetRawText()
    };

    private static string? FirstNullable(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}
