using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Domain.Design;

/// <summary>Fixed journey vocabulary from the spec: garments, sizes and measurement rules.</summary>
public static class JourneyCatalog
{
    public static readonly string[] Garments = ["blazer", "dress", "shirt"];

    public static readonly string[] Sizes = ["xs", "s", "m", "l", "xl", "xxl"];

    public static readonly string[] Units = ["cm", "in"];

    /// <summary>Required guided fields per garment. Shirt rules are OPEN (approval required).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> RequiredMeasurementFields =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["blazer"] = ["chest", "waist", "shoulder", "arm"],
            ["dress"] = ["chest", "waist", "shoulder", "arm", "hips", "height"],
            ["shirt"] = []
        };

    public static bool IsGarment(string? key) => key is not null && Garments.Contains(key, StringComparer.Ordinal);

    public static bool IsSize(string? key) => key is not null && Sizes.Contains(key, StringComparer.Ordinal);

    public static bool IsUnit(string? key) => key is not null && Units.Contains(key, StringComparer.Ordinal);

    public static bool IsShirt(string? key) => string.Equals(key, "shirt", StringComparison.Ordinal);
}

/// <summary>Seeded design catalog. Names are localized (English + Arabic).</summary>
public static class DesignCatalogSeed
{
    private static readonly DateTime SeedTime = new(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
    private static int _seq;

    public static readonly DesignCatalogOption[] Options =
    [
        // Garments (global catalog entries for the option lists)
        Option("blazer", "garment", "", "blazer", "Blazer", "بليزر"),
        Option("dress", "garment", "", "dress", "Dress", "فستان"),
        Option("shirt", "garment", "", "shirt", "Shirt", "قميص"),

        // Styles, scoped per garment
        Option("blazer", "style", "", "classic", "Classic", "كلاسيكي"),
        Option("blazer", "style", "", "modern", "Modern", "عصري"),
        Option("dress", "style", "", "classic", "Classic", "كلاسيكي"),
        Option("dress", "style", "", "modern", "Modern", "عصري"),
        Option("shirt", "style", "", "classic", "Classic", "كلاسيكي"),
        Option("shirt", "style", "", "modern", "Modern", "عصري"),

        // Colors
        Option("", "color", "", "olive", "Olive", "زيتي"),
        Option("", "color", "", "black", "Black", "أسود"),
        Option("", "color", "", "white", "White", "أبيض"),
        Option("", "color", "", "navy", "Navy", "كحلي"),

        // Fits
        Option("", "fit", "", "regular", "Regular", "عادي"),
        Option("", "fit", "", "slim", "Slim", "ضيق"),
        Option("", "fit", "", "relaxed", "Relaxed", "واسع"),

        // Materials
        Option("", "material", "", "linen", "Linen", "كتان"),
        Option("", "material", "", "cotton", "Cotton", "قطن"),
        Option("", "material", "", "wool", "Wool", "صوف"),

        // Details (sub-key = option group)
        Option("", "detail", "pocket", "flap", "Flap pocket", "جيب بغطاء"),
        Option("", "detail", "pocket", "patch", "Patch pocket", "جيب ملتصق"),

        // Extras
        Option("", "extra", "initials", "initials", "Initials", "الأحرف الأولى")
    ];

    private static DesignCatalogOption Option(
        string garment, string category, string subKey, string key, string nameEn, string nameAr)
    {
        _seq++;
        return new DesignCatalogOption
        {
            Id = new Guid($"c0{_seq:D6}-0000-4000-8000-000000000000"),
            Garment = garment,
            Category = category,
            SubKey = subKey,
            Key = key,
            NameEn = nameEn,
            NameAr = nameAr,
            SortOrder = _seq,
            IsActive = true,
            CreatedAtUtc = SeedTime
        };
    }
}
