using System.Net.Http.Json;
using NasijGradProject.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace NasijGradProject.Infrastructure.Email;

public class ResendEmailService(
    HttpClient http,
    IConfiguration configuration,
    ILogger<ResendEmailService> logger) : IEmailSender
{
    private const string DefaultAddress = "onboarding@resend.dev";
    private const string DisplayName = "Nasij";

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        var apiKey = configuration["RESEND_API_KEY"];
        var from = NormalizeFrom(configuration["EMAIL_FROM"]);

        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.StartsWith("replace-with"))
        {
            logger.LogWarning("RESEND_API_KEY missing - email to {To} skipped. Subject: {Subject}", to, subject);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new
        {
            from,
            to = new[] { to },
            subject,
            html = htmlBody
        });

        logger.LogInformation("Sending email to {To} with subject {Subject}", to, subject);

        var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            logger.LogError("Resend rejected the email to {To} with status {Status}: {Body}",
                to, (int)response.StatusCode, body);
            return;
        }

        logger.LogInformation("Email to {To} accepted by Resend with status {Status}", to, (int)response.StatusCode);
    }

    // Resend requires a "Name <address>" shaped sender to show a friendly name in inboxes.
    // When EMAIL_FROM is a bare address (the common misconfiguration) we add the Nasij name,
    // so the mail always arrives as "Nasij" instead of "onboarding".
    private static string NormalizeFrom(string? configured)
    {
        var value = string.IsNullOrWhiteSpace(configured) ? DefaultAddress : configured.Trim();

        return value.Contains('<') ? value : $"{DisplayName} <{value}>";
    }
}
