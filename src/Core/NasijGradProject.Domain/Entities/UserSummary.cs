using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

public class UserSummary : BaseEntity
{
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public AccountStatus AccountStatus { get; set; }
    public Role Role { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public CustomerType? CustomerType { get; set; }
    public string? Preferences { get; set; }

    public string? Specialization { get; set; }
    public string? Bio { get; set; }
    public int? ExperienceYears { get; set; }

    public string? FactoryName { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public string? Address { get; set; }
    public int? ProductionCapacityPerMonth { get; set; }

    public AdminRole? AdminRole { get; set; }
}
