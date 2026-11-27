using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

public class Admin : UserAccount
{
    public AdminRole AdminRole { get; set; }
}
