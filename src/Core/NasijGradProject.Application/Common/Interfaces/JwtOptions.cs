namespace NasijGradProject.Application.Common.Interfaces;

public class JwtOptions
{
    public string Key { get; set; } = null!;
    public string Issuer { get; set; } = "NasijGradProject";
    public string Audience { get; set; } = "NasijGradProject";
    public double DurationInDays { get; set; } = 7;
}
