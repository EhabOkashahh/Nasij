using System.Security.Claims;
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

namespace NasijGradProject.Application.Features.Auth.Commands.LoginUser;

public sealed class LoginUserCommandHandler(
    IApplicationDbContext db,
    IApplicationReadDbContext readDb,
    IPasswordHasher<UserAccount> passwordHasher,
    ITokenService tokenService,
    IDateTime clock,
    ILogger<LoginUserCommandHandler> logger) : IRequestHandler<LoginUserCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await db.Users.FirstOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
            throw new UnAuthorizedException(ErrorCodes.InvalidCredentials);

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (verification == PasswordVerificationResult.Failed)
            throw new UnAuthorizedException(ErrorCodes.InvalidCredentials);

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        if (user.AccountStatus != AccountStatus.Active)
            throw new UnAuthorizedException(ErrorCodes.AccountInactive);

        var now = clock.UtcNow;
        user.RecordLogin(now);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await UserSummarySync.UpsertAsync(readDb, user, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Logged in user {UserId} but failed to sync the read model", user.Id);
        }

        var expiresAt = tokenService.GetExpiry();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("accountStatus", user.AccountStatus.ToString())
        };

        var token = tokenService.GenerateAccessToken(claims, expiresAt);

        return new LoginResponse(token, expiresAt, user.Id, user.Name, user.Email, user.Role);
    }
}
