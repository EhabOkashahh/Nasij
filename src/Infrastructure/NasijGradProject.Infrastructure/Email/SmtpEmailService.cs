using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NasijGradProject.Domain.Interfaces;

namespace NasijGradProject.Infrastructure.Email;

public sealed class SmtpEmailService(
    ISmtpTransport transport,
    EmailOptions options,
    ILogger<SmtpEmailService> logger) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        if (!options.IsConfigured)
        {
            logger.LogWarning(
                "SMTP credentials are missing - email to {To} skipped. Subject: {Subject}",
                to,
                subject);
            return;
        }

        try
        {
            await transport.SendAsync(options, to, subject, htmlBody, ToPlainText(htmlBody), ct);
            logger.LogInformation(
                "Email to {To} sent via SMTP from {From} with subject {Subject}",
                to,
                options.FromHeader,
                subject);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SMTP failed to send the email to {To} with subject {Subject}", to, subject);
        }
    }

    private static string ToPlainText(string html)
    {
        var text = Regex.Replace(html, "<(script|style)[^>]*>.*?</\\1>", string.Empty,
            RegexOptions.Singleline | RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "<br\\s*/?>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "</(p|div|tr|h1|h2|h3|table)>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "<[^>]+>", string.Empty);
        text = WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, "[ \\t]+", " ");
        text = Regex.Replace(text, "\\n\\s*\\n+", "\n\n");

        return text.Trim();
    }
}
