namespace NasijGradProject.Domain.Entities;

public class Designer : UserAccount
{
    public string Specialization { get; set; } = null!;
    public string? Bio { get; set; }

    /// <summary>Stored in the ERD as "Experience"; the API keeps the ExperienceYears name.</summary>
    public int ExperienceYears { get; set; }

    public ICollection<PortfolioItem> PortfolioItems { get; set; } = new List<PortfolioItem>();
    public ICollection<Design> Designs { get; set; } = new List<Design>();
}
