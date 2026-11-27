using System.Security.Claims;

namespace NasijGradProject.Domain.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(IEnumerable<Claim> claims, DateTime? expiresAtUtc = null);
    DateTime GetExpiry();
}
