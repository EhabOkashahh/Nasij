using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

public class OneTimePassword : BaseEntity
{
    public string NormalizedEmail { get; set; } = null!;
    public OtpPurpose Purpose { get; set; }
    public string CodeHash { get; set; } = null!;
    public DateTime ExpiresAtUtc { get; set; }
    public int Attempts { get; set; }
}
