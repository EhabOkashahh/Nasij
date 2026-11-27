using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Auth;

public static class UserSummaryMapper
{
    public static UserSummary Create(UserAccount user)
    {
        var summary = new UserSummary { Id = user.Id };
        Apply(summary, user);
        return summary;
    }

    public static void Apply(UserSummary target, UserAccount user)
    {
        target.Name = user.Name;
        target.Email = user.Email;
        target.PhoneNumber = user.PhoneNumber;
        target.AccountStatus = user.AccountStatus;
        target.Role = user.Role;
        target.LastLoginAtUtc = user.LastLoginAtUtc;
        target.UpdatedAtUtc = DateTime.UtcNow;

        target.CustomerType = null;
        target.Preferences = null;
        target.Specialization = null;
        target.Bio = null;
        target.ExperienceYears = null;
        target.FactoryName = null;
        target.Country = null;
        target.City = null;
        target.Address = null;
        target.ProductionCapacityPerMonth = null;
        target.AdminRole = null;

        switch (user)
        {
            case Customer customer:
                target.CustomerType = customer.CustomerType;
                target.Preferences = customer.Preferences;
                break;
            case Designer designer:
                target.Specialization = designer.Specialization;
                target.Bio = designer.Bio;
                target.ExperienceYears = designer.ExperienceYears;
                break;
            case Factory factory:
                target.FactoryName = factory.FactoryName;
                target.Country = factory.Country;
                target.City = factory.City;
                target.Address = factory.Address;
                target.ProductionCapacityPerMonth = factory.ProductionCapacityPerMonth;
                break;
            case Admin admin:
                target.AdminRole = admin.AdminRole;
                break;
        }
    }
}
