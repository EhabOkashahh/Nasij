using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Queries.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(IApplicationReadDbContext readDb)
    : IRequestHandler<GetCurrentUserQuery, CurrentUserResponse>
{
    public async Task<CurrentUserResponse> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var summary = await readDb.UserSummaries
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.CurrentUserNotFound);

        return new CurrentUserResponse(
            summary.Id,
            summary.Name,
            summary.Email,
            summary.PhoneNumber,
            summary.AccountStatus,
            summary.Role,
            summary.CreatedAtUtc,
            summary.LastLoginAtUtc,
            summary.CustomerType,
            summary.Preferences,
            summary.Specialization,
            summary.Bio,
            summary.ExperienceYears,
            summary.FactoryName,
            summary.Country,
            summary.City,
            summary.Address,
            summary.ProductionCapacityPerMonth);
    }
}
