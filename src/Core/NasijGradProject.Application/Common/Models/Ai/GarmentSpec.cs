using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>
/// Central AI data contract. Property names are converted to snake_case on the
/// wire by <see cref="AiJson.SnakeCase"/> so the same class is used for both the
/// snake_case AI service and the camelCase frontend.
/// Unknown fields are preserved through <see cref="Extra"/>.
/// </summary>
public sealed class GarmentSpec
{
    public string GarmentCategory { get; set; } = "top";
    public string GarmentType { get; set; } = "shirt";
    public string GarmentSubtype { get; set; } = string.Empty;
    public string Silhouette { get; set; } = "regular";
    public string Neckline { get; set; } = "collar";
    public string Closure { get; set; } = "buttons";
    public string SleeveStyle { get; set; } = "long_cuff";
    public string PocketStyle { get; set; } = "none";
    public bool Darts { get; set; }
    public string HemStyle { get; set; } = "straight";
    public string FabricColor { get; set; } = "#F5F3EE";
    public string DesignNotes { get; set; } = string.Empty;
    public string SizeSystem { get; set; } = "ALPHA";
    public string GlobalSize { get; set; } = "M";
    public double ChestCm { get; set; }
    public double WaistCm { get; set; }
    public double HipCm { get; set; }
    public double ShoulderWidthCm { get; set; }
    public double SleeveLengthCm { get; set; }
    public double GarmentLengthCm { get; set; }
    public double InseamCm { get; set; }
    public double EaseCm { get; set; }
    public bool ShowDimensions { get; set; } = true;
    public FineConstructionDetails Details { get; set; } = new();
    public FabricSpec Fabric { get; set; } = new();
    public List<ArtworkPlacement> Artworks { get; set; } = new();
    public CareLabelSpec CareLabel { get; set; } = new();
    public List<string> ExtractedPalette { get; set; } = new();
    public List<string> ConfidenceNotes { get; set; } = new();
    public string? CustomPrintTileUri { get; set; }
    public List<JsonObject> Colorways { get; set; } = new();
    public CostingSpec Costing { get; set; } = new();
    public EveningDressDetails EveningDetails { get; set; } = new();
    public SeamAndTrimSpec SeamTrim { get; set; } = new();
    public List<AtelierCritique> Critiques { get; set; } = new();
    public List<JsonObject> SmartSuggestions { get; set; } = new();
    public bool ShowSeamInset { get; set; } = true;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}
