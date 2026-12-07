using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Features.Auth.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Commands.LoginUser;

public sealed class LoginUserCommandHandler(
    IUnitOfWork unitOfWork,
    IApplicationReadDbContext readDb,
    IPasswordHasher<UserAccount> passwordHasher,
    ITokenService tokenService,
    IDateTime clock,
    ILogger<LoginUserCommandHandler> logger) : IRequestHandler<LoginUserCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await unitOfWork.GetRepository<Guid, UserAccount>()
            .GetFirstOrDefaultAsync(
                new UserByNormalizedEmailSpec(normalizedEmail),
                cancellationToken,
                changeTracker: true);

        if (user is null)
            throw new UnAuthorizedException(ErrorCodes.InvalidCredentials);

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (verification == PasswordVerificationResult.Failed)
            throw new UnAuthorizedException(ErrorCodes.InvalidCredentials);

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        if (user.AccountStatus == AccountStatus.PendingVerification)
            throw new ForbiddenException(ErrorCodes.EmailNotVerified);

        if (user.AccountStatus != AccountStatus.Active)
            throw new UnAuthorizedException(ErrorCodes.AccountInactive);

        var now = clock.UtcNow;
        user.RecordLogin(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await UserSummarySync.UpsertAsync(readDb, user, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Logged in user {UserId} but failed to sync the read model", user.Id);
        }

        return AuthResponseFactory.CreateLoginResponse(tokenService, user);
    }
}
