namespace NasijGradProject.Application.Features.Auth;

public static class EmailTemplates
{
    public static (string Subject, string HtmlBody) Verification(string code) => (
        "Verify your NASIJ email",
        Build("Verify your email", code, "Enter this code to activate your NASIJ account."));

    public static (string Subject, string HtmlBody) PasswordReset(string code) => (
        "Reset your NASIJ password",
        Build("Reset your password", code, "Enter this code to choose a new password for your NASIJ account."));

    private static string Build(string heading, string code, string message) =>
        $"""
        <div style="font-family:Arial,sans-serif;max-width:560px">
          <h2>{heading}</h2>
          <p>{message}</p>
          <p style="font-size:28px;font-weight:bold;letter-spacing:6px">{code}</p>
          <p>This code expires soon and can be used once. If you didn't request it, you can ignore this email.</p>
        </div>
        """;
}
