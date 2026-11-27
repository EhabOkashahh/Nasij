using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Commands.VerifyEmail;

public sealed class VerifyEmailCommandHandler(
    IApplicationDbContext db,
    IApplicationReadDbContext readDb,
    IOtpService otpService,
    ITokenService tokenService,
    IDateTime clock,
    ILogger<VerifyEmailCommandHandler> logger) : IRequestHandler<VerifyEmailCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        await otpService.VerifyAsync(
            request.Email,
            OtpPurpose.EmailVerification,
            request.Code.Trim(),
            cancellationToken);

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await db.Users.FirstOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken)
            ?? throw new BadRequestException(ErrorCodes.OtpInvalid);

        user.AccountStatus = Domain.Enums.AccountStatus.Active;
        user.RecordLogin(clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await UserSummarySync.UpsertAsync(readDb, user, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Verified email for user {UserId} but failed to sync the read model", user.Id);
        }

        return AuthResponseFactory.CreateLoginResponse(tokenService, user);
    }
}
