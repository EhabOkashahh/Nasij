using FluentAssertions;
using NasijGradProject.Application.Features.Auth;

namespace NasijGradProject.Tests;

public class EmailTemplatesTests
{
    [Fact]
    public void Verification_RendersCodeBrandingAndExpiry()
    {
        var (subject, body) = EmailTemplates.Verification("428931", 10);

        subject.Should().Be("Your Nasij verification code");
        body.Should().Contain("428931");
        body.Should().Contain("Verify your email");
        body.Should().Contain("Expires in 10 minutes");
        body.Should().Contain("#0E6F59");
        body.Should().Contain("#F8F3EA"); // warm beige card instead of white
        body.Should().Contain("Nasij");
        body.Should().NotContain("{{");
    }

    [Fact]
    public void PasswordReset_RendersCodeBrandingAndExpiry()
    {
        var (subject, body) = EmailTemplates.PasswordReset("654321", 15);

        subject.Should().Be("Your Nasij password reset code");
        body.Should().Contain("654321");
        body.Should().Contain("Reset your password");
        body.Should().Contain("Expires in 15 minutes");
        body.Should().NotContain("{{");
    }

    [Fact]
    public void Verification_HasInboxPreheaderAndPlainTextFriendlyFooter()
    {
        var (_, body) = EmailTemplates.Verification("111222", 10);

        body.Should().Contain("display:none");
        body.Should().Contain("Your Nasij verification code is 111222");
        body.Should().Contain("If you didn't request this");
        body.Should().Contain("nasij.runasp.net");
        body.Should().Contain("viewport");
    }

    [Fact]
    public void Templates_CanBeWrittenAsHtmlPreview()
    {
        var root = FindRepositoryRoot();
        if (root is null)
            return;

        var previewDirectory = Path.Combine(root, "artifacts", "email-preview");
        Directory.CreateDirectory(previewDirectory);

        var verification = EmailTemplates.Verification("428931", 10).HtmlBody;
        var reset = EmailTemplates.PasswordReset("654321", 10).HtmlBody;

        File.WriteAllText(Path.Combine(previewDirectory, "verification.html"), verification);
        File.WriteAllText(Path.Combine(previewDirectory, "password-reset.html"), reset);

        File.Exists(Path.Combine(previewDirectory, "verification.html")).Should().BeTrue();
    }

    private static string? FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return null;
    }
}
