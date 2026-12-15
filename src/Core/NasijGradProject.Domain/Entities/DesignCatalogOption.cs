namespace NasijGradProject.Domain.Entities;

/// <summary>A localized design option the customer can pick (style, color, fit, material, detail, extra).</summary>
public class DesignCatalogOption : BaseEntity
{
    /// <summary>Garment key the option is scoped to; empty means it applies to every garment.</summary>
    public string Garment { get; set; } = "";

    /// <summary>style | color | fit | material | detail | extra | garment</summary>
    public string Category { get; set; } = null!;

    /// <summary>Sub-key for details/extras (for example "pocket" or "initials"); empty otherwise.</summary>
    public string SubKey { get; set; } = "";
    public string Key { get; set; } = null!;

    public string NameEn { get; set; } = null!;
    public string NameAr { get; set; } = null!;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
