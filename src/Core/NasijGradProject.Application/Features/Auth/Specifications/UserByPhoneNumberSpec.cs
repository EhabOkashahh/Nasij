using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Auth.Specifications;

/// <summary>Account lookup by phone number (registration uniqueness check).</summary>
public sealed class UserByPhoneNumberSpec : Specifications<Guid, UserAccount>
{
    public UserByPhoneNumberSpec(string phoneNumber)
        : base(user => user.PhoneNumber == phoneNumber)
    {
    }
}
