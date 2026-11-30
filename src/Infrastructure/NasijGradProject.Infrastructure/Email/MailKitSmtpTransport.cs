using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace NasijGradProject.Infrastructure.Email;

public sealed class MailKitSmtpTransport : ISmtpTransport
{
    private const int TimeoutMilliseconds = 15_000;

    public async Task SendAsync(
        EmailOptions options,
        string to,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(options.FromHeader));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new BodyBuilder
        {
            HtmlBody = htmlBody,
            TextBody = textBody
        }.ToMessageBody();

        using var client = new SmtpClient { Timeout = TimeoutMilliseconds };

        await client.ConnectAsync(options.Host, options.Port, SecureSocketOptions.StartTls, cancellationToken);
        await client.AuthenticateAsync(options.User!, options.Password!, cancellationToken);
        await client.SendAsync(FormatOptions.Default, new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
