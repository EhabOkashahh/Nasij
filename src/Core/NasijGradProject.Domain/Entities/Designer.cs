namespace NasijGradProject.Domain.Entities;

public class Designer : UserAccount
{
    public string Specialization { get; set; } = null!;
    public string? Bio { get; set; }
    public int ExperienceYears { get; set; }
}
