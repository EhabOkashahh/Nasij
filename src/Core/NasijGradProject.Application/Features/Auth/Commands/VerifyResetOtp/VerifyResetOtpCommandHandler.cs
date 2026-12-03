using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Commands.VerifyResetOtp;

public sealed class VerifyResetOtpCommandHandler(
    IApplicationDbContext db,
    IOtpService otpService) : IRequestHandler<VerifyResetOtpCommand, VerifyResetOtpResponse>
{
    public async Task<VerifyResetOtpResponse> Handle(VerifyResetOtpCommand request, CancellationToken cancellationToken)
    {
        // Consumes the password reset code on success (single use, as built).
        await otpService.VerifyAsync(
            request.Email,
            OtpPurpose.PasswordReset,
            request.Code.Trim(),
            cancellationToken);

        // A previous ticket that was never used would block issuing a new one.
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var staleTickets = await db.OneTimePasswords
            .Where(x => x.NormalizedEmail == normalizedEmail && x.Purpose == OtpPurpose.PasswordResetTicket)
            .ToListAsync(cancellationToken);
        if (staleTickets.Count > 0)
        {
            db.OneTimePasswords.RemoveRange(staleTickets);
            await db.SaveChangesAsync(cancellationToken);
        }

        var ticket = await otpService.IssueAsync(
            request.Email,
            OtpPurpose.PasswordResetTicket,
            cancellationToken)
            ?? throw new BadRequestException(ErrorCodes.ResetInvalid);

        return new VerifyResetOtpResponse(ticket.Code, ticket.ExpiresAtUtc);
    }
}
