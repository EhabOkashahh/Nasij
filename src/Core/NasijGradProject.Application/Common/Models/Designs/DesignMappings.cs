using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Common.Models.Designs;

public static class DesignMappings
{
    public static DesignRevisionResponse ToResponse(DesignRevision revision) =>
        new(
            revision.Id,
            revision.DesignId,
            revision.RevisionNumber,
            DesignSpec.Deserialize(revision.SpecJson),
            revision.Notes,
            revision.Instruction,
            revision.EngineUsed,
            revision.FrontPngUrl,
            revision.FrontSvgUrl,
            revision.BackPngUrl,
            revision.BackSvgUrl,
            revision.FrontEditorialFlatUrl,
            revision.BackEditorialFlatUrl,
            revision.CreatedAtUtc);

    public static DesignResponse ToResponse(Design design, IEnumerable<DesignRevision> revisions)
    {
        var list = revisions.ToList();
        var current = design.CurrentRevisionId is { } currentId
            ? list.FirstOrDefault(revision => revision.Id == currentId)
            : null;

        return new DesignResponse(
            design.Id,
            design.Title,
            design.Description,
            design.Status,
            design.CurrentRevisionId,
            list.Count,
            design.CreatedAtUtc,
            design.UpdatedAtUtc,
            current is null ? null : ToResponse(current));
    }

    public static DesignDetailResponse ToDetail(Design design, IEnumerable<DesignRevision> revisions)
    {
        var ordered = revisions.OrderBy(revision => revision.RevisionNumber).ToList();

        return new DesignDetailResponse(
            design.Id,
            design.Title,
            design.Description,
            design.Status,
            design.CurrentRevisionId,
            ordered.Count,
            design.CreatedAtUtc,
            design.UpdatedAtUtc,
            ordered.Select(ToResponse).ToList());
    }

    public static TechPackResponse ToResponse(TechPack techPack) =>
        new(
            techPack.Id,
            techPack.DesignRevision.DesignId,
            techPack.DesignRevisionId,
            techPack.StyleId,
            techPack.Status,
            techPack.HtmlUrl,
            techPack.PdfUrl,
            techPack.SvgUrl,
            techPack.ImageUrl,
            DesignJson.ParseObject(techPack.ResponseJson),
            techPack.CreatedAtUtc);

    public static FabricEstimateResponse ToResponse(FabricEstimate estimate) =>
        new(
            estimate.Id,
            estimate.DesignRevision.DesignId,
            estimate.DesignRevisionId,
            estimate.NetMeters,
            estimate.WastagePercent,
            estimate.TotalMeters,
            estimate.EstimatedWeightG,
            estimate.FabricWidthCm,
            estimate.FabricGsm,
            DesignJson.ParseObject(estimate.ResponseJson),
            estimate.CreatedAtUtc);
}
