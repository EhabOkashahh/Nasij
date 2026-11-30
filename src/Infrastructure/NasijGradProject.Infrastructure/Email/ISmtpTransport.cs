namespace NasijGradProject.Infrastructure.Email;

public interface ISmtpTransport
{
    Task SendAsync(
        EmailOptions options,
        string to,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken cancellationToken);
}
