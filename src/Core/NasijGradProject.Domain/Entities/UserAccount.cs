using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

public class UserAccount : BaseEntity
{
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string NormalizedEmail { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public string PasswordHash { get; set; } = null!;
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public Role Role { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public void RecordLogin(DateTime utcNow)
    {
        LastLoginAtUtc = utcNow;
    }
}
