namespace NasijGradProject.Domain.Entities;

/// <summary>A labelled set of body measurements for a customer (e.g. "Default", "Jacket").</summary>
public class Measurement : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string Label { get; set; } = "Default";

    public decimal? Height { get; set; }
    public decimal? Weight { get; set; }
    public decimal? Chest { get; set; }
    public decimal? Waist { get; set; }
    public decimal? Hip { get; set; }
    public decimal? ShoulderWidth { get; set; }

    /// <summary>Extra measurement kept from the legacy customer columns to preserve production data.</summary>
    public decimal? Inseam { get; set; }

    /// <summary>Extra measurement kept from the legacy customer columns to preserve production data.</summary>
    public decimal? SleeveLength { get; set; }

    /// <summary>Unit the numeric values are expressed in (cm, in, kg...).</summary>
    public string? Unit { get; set; }
}
