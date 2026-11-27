using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

public class Customer : UserAccount
{
    public CustomerType CustomerType { get; set; }
    public string? Preferences { get; set; }
}
