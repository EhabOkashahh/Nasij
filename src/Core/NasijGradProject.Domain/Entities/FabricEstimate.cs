namespace NasijGradProject.Domain.Entities;

/// <summary>Persisted deterministic fabric consumption result for a revision.</summary>
public class FabricEstimate : BaseEntity
{
    public Guid DesignRevisionId { get; set; }
    public DesignRevision DesignRevision { get; set; } = null!;

    public double NetMeters { get; set; }
    public double WastagePercent { get; set; }
    public double TotalMeters { get; set; }
    public double EstimatedWeightG { get; set; }
    public double? FabricWidthCm { get; set; }
    public double? FabricGsm { get; set; }

    public string ResponseJson { get; set; } = "{}";
}
