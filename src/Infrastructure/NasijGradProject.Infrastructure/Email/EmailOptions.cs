using Microsoft.Extensions.Configuration;

namespace NasijGradProject.Infrastructure.Email;

public sealed class EmailOptions
{
    private const string DefaultHost = "smtp.gmail.com";
    private const int DefaultPort = 587;
    private const string DefaultDisplayName = "Nasij";

    public string Host { get; init; } = DefaultHost;
    public int Port { get; init; } = DefaultPort;
    public string? User { get; init; }
    public string? Password { get; init; }
    public string DisplayName { get; init; } = DefaultDisplayName;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(User) && !string.IsNullOrWhiteSpace(Password);

    // Gmail refuses to send from an address other than the authenticated user,
    // so the configured sender address is always replaced by SMTP_USER.
    public string FromAddress => User ?? string.Empty;

    public string FromHeader => $"{DisplayName} <{FromAddress}>";

    public static EmailOptions FromConfiguration(IConfiguration configuration)
    {
        var host = configuration["SMTP_HOST"];
        var port = configuration["SMTP_PORT"];

        return new EmailOptions
        {
            Host = string.IsNullOrWhiteSpace(host) ? DefaultHost : host.Trim(),
            Port = int.TryParse(port, out var parsed) && parsed > 0 ? parsed : DefaultPort,
            User = configuration["SMTP_USER"]?.Trim(),
            Password = configuration["SMTP_PASSWORD"],
            DisplayName = ParseDisplayName(configuration["EMAIL_FROM"])
        };
    }

    private static string ParseDisplayName(string? emailFrom)
    {
        if (string.IsNullOrWhiteSpace(emailFrom))
            return DefaultDisplayName;

        var trimmed = emailFrom.Trim();
        var openBracket = trimmed.IndexOf('<');
        if (openBracket <= 0)
            return DefaultDisplayName;

        var name = trimmed[..openBracket].Trim().Trim('"');
        return string.IsNullOrWhiteSpace(name) ? DefaultDisplayName : name;
    }
}
