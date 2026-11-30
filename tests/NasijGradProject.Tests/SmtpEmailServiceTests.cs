using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NasijGradProject.Infrastructure.Email;
using NSubstitute;

namespace NasijGradProject.Tests;

public class SmtpEmailServiceTests
{
    private static readonly EmailOptions Options = new()
    {
        Host = "smtp.gmail.com",
        Port = 587,
        User = "ehabokashah@gmail.com",
        Password = "app-password",
        DisplayName = "Nasij"
    };

    [Fact]
    public async Task SendAsync_UsesNasijSenderAndBothBodyFormats()
    {
        var transport = Substitute.For<ISmtpTransport>();
        var service = new SmtpEmailService(transport, Options, NullLogger<SmtpEmailService>.Instance);

        await service.SendAsync(
            "someone@example.com",
            "Your Nasij verification code",
            "<p>Use 123456 to verify.</p>",
            CancellationToken.None);

        await transport.Received(1).SendAsync(
            Options,
            "someone@example.com",
            "Your Nasij verification code",
            Arg.Is<string>(html => html.Contains("123456")),
            Arg.Is<string>(text => text.Contains("123456") && !text.Contains("<p>")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void FromHeader_IsNasijWithTheConfiguredAddress()
    {
        Options.FromHeader.Should().Be("Nasij <ehabokashah@gmail.com>");
        Options.FromAddress.Should().Be("ehabokashah@gmail.com");
    }

    [Fact]
    public async Task SendAsync_MissingCredentials_SkipsTheTransport()
    {
        var unconfigured = new EmailOptions { User = null, Password = null };
        var transport = Substitute.For<ISmtpTransport>();
        var service = new SmtpEmailService(transport, unconfigured, NullLogger<SmtpEmailService>.Instance);

        var act = () => service.SendAsync("someone@example.com", "Subject", "<p>123456</p>", CancellationToken.None);

        await act.Should().NotThrowAsync();
        await transport.DidNotReceiveWithAnyArgs().SendAsync(
            default!, default!, default!, default!, default!, default);
    }

    [Fact]
    public async Task SendAsync_WhenTransportFails_DoesNotThrow()
    {
        var transport = Substitute.For<ISmtpTransport>();
        transport.SendAsync(
                Arg.Any<EmailOptions>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("smtp server unavailable")));

        var service = new SmtpEmailService(transport, Options, NullLogger<SmtpEmailService>.Instance);

        var act = () => service.SendAsync("someone@example.com", "Subject", "<p>123456</p>", CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public void FromConfiguration_DefaultsToGmailStartTlsSettings()
    {
        var options = EmailOptions.FromConfiguration(BuildConfiguration(new Dictionary<string, string?>()));

        options.Host.Should().Be("smtp.gmail.com");
        options.Port.Should().Be(587);
        options.DisplayName.Should().Be("Nasij");
        options.IsConfigured.Should().BeFalse();
    }

    [Fact]
    public void FromConfiguration_ReadsSenderAddressAndDisplayName()
    {
        var options = EmailOptions.FromConfiguration(BuildConfiguration(new Dictionary<string, string?>
        {
            ["SMTP_HOST"] = "smtp.example.com",
            ["SMTP_PORT"] = "465",
            ["SMTP_USER"] = "nasij@example.com",
            ["SMTP_PASSWORD"] = "secret",
            ["EMAIL_FROM"] = "NASIJ Team <ignored@example.com>"
        }));

        options.Host.Should().Be("smtp.example.com");
        options.Port.Should().Be(465);
        options.IsConfigured.Should().BeTrue();
        options.DisplayName.Should().Be("NASIJ Team");

        // The address is always the authenticated SMTP user, never EMAIL_FROM's address.
        options.FromHeader.Should().Be("NASIJ Team <nasij@example.com>");
    }

    [Fact]
    public void FromConfiguration_InvalidPort_FallsBackTo587()
    {
        var options = EmailOptions.FromConfiguration(BuildConfiguration(new Dictionary<string, string?>
        {
            ["SMTP_PORT"] = "not-a-number"
        }));

        options.Port.Should().Be(587);
    }

    private static IConfiguration BuildConfiguration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
