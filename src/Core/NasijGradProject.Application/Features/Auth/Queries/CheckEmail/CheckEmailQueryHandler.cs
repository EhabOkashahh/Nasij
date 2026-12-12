using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Auth.Queries.CheckEmail;

public sealed class CheckEmailQueryHandler(IApplicationDbContext db)
    : IRequestHandler<CheckEmailQuery, CheckEmailResponse>
{
    public async Task<CheckEmailResponse> Handle(CheckEmailQuery request, CancellationToken cancellationToken)
    {
        var email = request.Email!.Trim();
        var normalizedEmail = email.ToUpperInvariant();

        var exists = await db.Users
            .AsNoTracking()
            .AnyAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

        if (!exists)
            throw new NotFoundException(ErrorCodes.EmailNotFound);

        return new CheckEmailResponse(
            email.ToLowerInvariant(),
            true,
            ErrorMessages.Get(ErrorCodes.EmailRegistered, "en"));
    }
}
