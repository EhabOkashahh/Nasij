using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>The customer's saved measurement profile (one row per customer). Sensitive personal data.</summary>
public class MeasurementProfile : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public MeasurementProfileMethod Method { get; set; }
    public SizingUnit? Unit { get; set; }
    public string? Garment { get; set; }

    public decimal? Chest { get; set; }
    public decimal? Waist { get; set; }
    public decimal? Shoulder { get; set; }
    public decimal? Arm { get; set; }
    public decimal? Hips { get; set; }
    public decimal? Height { get; set; }
}
