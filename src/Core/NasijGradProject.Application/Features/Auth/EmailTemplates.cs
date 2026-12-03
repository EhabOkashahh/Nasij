namespace NasijGradProject.Application.Features.Auth;

public static class EmailTemplates
{
    public static (string Subject, string HtmlBody) Verification(string code, int ttlMinutes) => (
        "Your Nasij verification code",
        Build(
            preheader: $"Your Nasij verification code is {code}. It expires in {ttlMinutes} minutes.",
            heading: "Verify your email",
            message: "Enter this code to activate your Nasij account.",
            code: code,
            ttlMinutes: ttlMinutes));

    public static (string Subject, string HtmlBody) PasswordReset(string code, int ttlMinutes) => (
        "Your Nasij password reset code",
        Build(
            preheader: $"Your Nasij password reset code is {code}. It expires in {ttlMinutes} minutes.",
            heading: "Reset your password",
            message: "Enter this code to choose a new password for your Nasij account.",
            code: code,
            ttlMinutes: ttlMinutes));

    private static string Build(
        string preheader,
        string heading,
        string message,
        string code,
        int ttlMinutes) => $$"""
        <!DOCTYPE html>
        <html lang="en" xmlns="http://www.w3.org/1999/xhtml">
        <head>
          <meta charset="utf-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1" />
          <meta name="color-scheme" content="light" />
          <meta name="supported-color-schemes" content="light" />
          <title>{{heading}}</title>
          <style>
            body { margin: 0; padding: 0; background-color: #F3F7F5; }
            table { border-collapse: collapse; }
            @media only screen and (max-width: 600px) {
              .container { width: 100% !important; }
              .gutter { padding-left: 24px !important; padding-right: 24px !important; }
              .code { font-size: 28px !important; letter-spacing: 7px !important; }
              .wordmark { font-size: 26px !important; }
            }
          </style>
        </head>
        <body style="margin:0;padding:0;background-color:#F3F7F5;">
          <div style="display:none;font-size:1px;line-height:1px;max-height:0;max-width:0;opacity:0;overflow:hidden;color:#F3F7F5;">{{preheader}}</div>
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="#F3F7F5" style="background-color:#F3F7F5;">
            <tr>
              <td align="center" style="padding:32px 16px;">
                <table role="presentation" class="container" width="600" cellpadding="0" cellspacing="0" border="0" style="width:600px;max-width:600px;background-color:#F8F3EA;border:1px solid #DCEAE4;border-radius:16px;overflow:hidden;">
                  <tr>
                    <td bgcolor="#0E6F59" style="background-color:#0E6F59;background-image:linear-gradient(135deg,#0E6F59 0%,#042C23 100%);padding:28px 40px 24px 40px;text-align:center;">
                      <div class="wordmark" style="font-family:Georgia,'Times New Roman',serif;font-size:30px;line-height:34px;letter-spacing:6px;color:#FFFFFF;">Nasij</div>
                      <div style="height:1px;line-height:1px;font-size:0;background-color:#118369;width:56px;margin:14px auto 0;">&nbsp;</div>
                    </td>
                  </tr>
                  <tr>
                    <td class="gutter" style="padding:36px 44px 0 44px;">
                      <h1 style="margin:0 0 10px 0;font-family:Arial,Helvetica,sans-serif;font-size:22px;line-height:30px;color:#011712;font-weight:bold;">{{heading}}</h1>
                      <p style="margin:0;font-family:Arial,Helvetica,sans-serif;font-size:15px;line-height:23px;color:#5B7770;">{{message}}</p>
                    </td>
                  </tr>
                  <tr>
                    <td class="gutter" align="center" style="padding:26px 44px 0 44px;">
                      <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 auto;">
                        <tr>
                          <td align="center" bgcolor="#F3F7F5" style="background-color:#F3F7F5;border:1px solid #CFE3DA;border-radius:12px;padding:18px 30px;">
                            <span class="code" style="font-family:'Courier New',Consolas,monospace;font-size:34px;line-height:40px;letter-spacing:10px;color:#0E6F59;font-weight:bold;">{{code}}</span>
                          </td>
                        </tr>
                      </table>
                      <p style="margin:14px 0 0 0;font-family:Arial,Helvetica,sans-serif;font-size:13px;line-height:20px;color:#5B7770;">Expires in {{ttlMinutes}} minutes &middot; single use</p>
                    </td>
                  </tr>
                  <tr>
                    <td class="gutter" style="padding:28px 44px 32px 44px;">
                      <div style="height:1px;line-height:1px;font-size:0;background-color:#E4EFEA;">&nbsp;</div>
                      <p style="margin:18px 0 0 0;font-family:Arial,Helvetica,sans-serif;font-size:12px;line-height:19px;color:#5B7770;">If you didn't request this, you can safely ignore this email.</p>
                      <p style="margin:6px 0 0 0;font-family:Arial,Helvetica,sans-serif;font-size:12px;line-height:19px;color:#93A8A2;">Nasij &middot; nasij.runasp.net</p>
                    </td>
                  </tr>
                </table>
              </td>
            </tr>
          </table>
        </body>
        </html>
        """;
}
