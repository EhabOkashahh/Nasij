using System.Text.Json;
using System.Text.Json.Serialization;

namespace NasijGradProject.Application.Common.Models.Ai;

public sealed class FineConstructionDetails
{
    public int ButtonCount { get; set; } = 2;
    public double LapelWidthCm { get; set; } = 7.5;
    public string CollarSpread { get; set; } = "classic";
    public string CuffStyle { get; set; } = "plain_hem";
    public string StitchingDetail { get; set; } = "single_topstitch";
    public string BackVent { get; set; } = "none";
    public string LiningType { get; set; } = "unlined";
    public string HardwareFinish { get; set; } = "tonal_matte";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class FabricSpec
{
    public string WeavePattern { get; set; } = "solid_matte";
    public string SecondaryColor { get; set; } = "#1F2933";
    public string PatternScale { get; set; } = "medium";
    public string FabricComposition { get; set; } = "100% Cotton";
    public int FabricGsm { get; set; } = 220;
    public int FabricWidthCm { get; set; } = 150;
    public double ShrinkagePct { get; set; } = 2.5;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class ArtworkPlacement
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = "Brand Crest";
    public string Zone { get; set; } = "left_chest";
    public string Technique { get; set; } = "screen_print";
    public double WidthCm { get; set; } = 8;
    public double HeightCm { get; set; } = 8;
    public double OffsetFromNeckCm { get; set; } = 18;
    public double? XPct { get; set; }
    public double? YPct { get; set; }
    public string? ImageDataUri { get; set; }
    public int ColorCount { get; set; } = 2;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class CareLabelSpec
{
    public string BrandName { get; set; } = "NASIJ";
    public string OriginCountry { get; set; } = "Made in Egypt";
    public List<string> CareInstructions { get; set; } = new();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class CostingSpec
{
    public double FabricPricePerM { get; set; } = 8.5;
    public double TrimCost { get; set; } = 2.4;
    public double ArtworkCost { get; set; }
    public double CmLaborCost { get; set; } = 12;
    public string Currency { get; set; } = "USD";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class EveningDressDetails
{
    public bool CorsetBoning { get; set; }
    public string SkirtVolume { get; set; } = "fitted";
    public string LegSlit { get; set; } = "none";
    public string BackStyle { get; set; } = "standard_zip";
    public string TrainLength { get; set; } = "none";
    public bool DrapingPleats { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class SeamAndTrimSpec
{
    public string SeamType { get; set; } = "lockstitch_301";
    public int StitchesPerInch { get; set; } = 12;
    public string ButtonLigneSize { get; set; } = "24L (15mm)";
    public string ZipperSpec { get; set; } = "None";
    public string EdgeFinish { get; set; } = "clean_faced";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class AtelierCritique
{
    public string Severity { get; set; } = "warning";
    public string Title { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public string AutoFixPrompt { get; set; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}
