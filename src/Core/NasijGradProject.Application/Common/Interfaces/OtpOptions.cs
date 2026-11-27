namespace NasijGradProject.Application.Common.Interfaces;

public class OtpOptions
{
    public string Secret { get; set; } = null!;
    public int TtlMinutes { get; set; } = 10;
    public int MaxAttempts { get; set; } = 5;
}
