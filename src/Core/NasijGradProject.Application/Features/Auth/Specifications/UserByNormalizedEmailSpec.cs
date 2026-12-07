using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Auth.Specifications;

/// <summary>Account lookup by the normalized (upper-case) email used for indexing.</summary>
public sealed class UserByNormalizedEmailSpec : Specifications<Guid, UserAccount>
{
    public UserByNormalizedEmailSpec(string normalizedEmail)
        : base(user => user.NormalizedEmail == normalizedEmail)
    {
    }
}
