using System.Text.Json.Nodes;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Common.Interfaces;

public interface INasijAiClient
{
    Task<JsonObject> ImageToSketchAsync(ImageToSketchInput input, CancellationToken cancellationToken);

    Task<JsonObject> SketchToSketchAsync(SketchToSketchInput input, CancellationToken cancellationToken);

    Task<JsonObject> RecalculateSizeAsync(RecalculateSizeInput input, CancellationToken cancellationToken);

    Task<JsonObject> RenderAsync(GarmentSpec spec, CancellationToken cancellationToken);

    Task<JsonObject> GenerateTechPackAsync(TechPackInput input, CancellationToken cancellationToken);

    Task<JsonObject> EstimateFabricAsync(GarmentSpec spec, CancellationToken cancellationToken);

    Task<JsonObject> RenderBottomAsync(RenderBottomInput input, CancellationToken cancellationToken);

    Task<JsonObject> MashupToSketchAsync(MashupToSketchInput input, CancellationToken cancellationToken);

    Task<AiBinaryResponse> ExportCadSvgAsync(ExportCadSvgInput input, CancellationToken cancellationToken);

    Task<JsonObject> EditorialFlatAsync(EditorialFlatInput input, CancellationToken cancellationToken);

    Task<JsonObject> UploadArtworkAsync(UploadArtworkInput input, CancellationToken cancellationToken);

    Task<JsonObject> UpdateArtworkPositionAsync(UpdateArtworkPositionInput input, CancellationToken cancellationToken);

    Task<JsonObject> GeneratePatternAsync(GeneratePatternInput input, CancellationToken cancellationToken);

    Task<JsonObject> GetSizeChartAsync(CancellationToken cancellationToken);

    Task<JsonObject> GetFabricPresetsAsync(CancellationToken cancellationToken);

    Task<AiMediaContent> GetMediaAsync(string path, string? query, CancellationToken cancellationToken);
}
