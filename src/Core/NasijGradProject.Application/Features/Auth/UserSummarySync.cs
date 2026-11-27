using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Auth;

public static class UserSummarySync
{
    public static async Task UpsertAsync(
        IApplicationReadDbContext readDb,
        UserAccount user,
        CancellationToken ct)
    {
        var summary = await readDb.UserSummaries.FirstOrDefaultAsync(x => x.Id == user.Id, ct);

        if (summary is null)
            readDb.UserSummaries.Add(UserSummaryMapper.Create(user));
        else
            UserSummaryMapper.Apply(summary, user);

        await readDb.SaveChangesAsync(ct);
    }
}
