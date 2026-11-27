using System.Security.Claims;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Interfaces;

namespace NasijGradProject.Application.Features.Auth;

public static class AuthResponseFactory
{
    public static LoginResponse CreateLoginResponse(ITokenService tokenService, UserAccount user)
    {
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
