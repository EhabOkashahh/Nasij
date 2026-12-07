using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.Auth.Specifications;

/// <summary>
/// Unused password-reset tickets for one email. A ticket left behind by an abandoned
/// reset must be cleared before a new one can be issued.
/// </summary>
public sealed class PasswordResetTicketsByEmailSpec : Specifications<Guid, OneTimePassword>
{
    public PasswordResetTicketsByEmailSpec(string normalizedEmail)
        : base(otp => otp.NormalizedEmail == normalizedEmail &&
                      otp.Purpose == OtpPurpose.PasswordResetTicket)
    {
    }
}
