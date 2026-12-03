using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler(
    IApplicationDbContext db,
    IApplicationReadDbContext readDb,
    IOtpService otpService,
    IPasswordHasher<UserAccount> passwordHasher,
    ITokenService tokenService,
    IDateTime clock,
    ILogger<ResetPasswordCommandHandler> logger) : IRequestHandler<ResetPasswordCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        await otpService.VerifyAsync(
            request.Email,
            OtpPurpose.PasswordResetTicket,
            request.Ticket.Trim(),
            cancellationToken);

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await db.Users.FirstOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken)
            ?? throw new BadRequestException(ErrorCodes.ResetInvalid);

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.RecordLogin(clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await UserSummarySync.UpsertAsync(readDb, user, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Reset password for user {UserId} but failed to sync the read model", user.Id);
        }

        return AuthResponseFactory.CreateLoginResponse(tokenService, user);
    }
}
