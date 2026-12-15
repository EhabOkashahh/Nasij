using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Pagination;
using NasijGradProject.Application.Features.Designers.Queries.GetPublicDesigners;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Tests;

public class GetPublicDesignersQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsStablePagedDesignersWithoutDuplicates()
    {
        await using var db = CreateDb();
        db.Users.AddRange(
            MakeDesigner("Amina", "Couture"),
            MakeDesigner("Basma", "Bridal"),
            MakeDesigner("Carmen", "Streetwear"));
        await db.SaveChangesAsync();

        var handler = new GetPublicDesignersQueryHandler(new UnitOfWork(db));

        var page1 = await handler.Handle(new GetPublicDesignersQuery(null, 2, null), CancellationToken.None);
        page1.Items.Select(x => x.DisplayName).Should().Equal("Amina", "Basma");
        page1.NextCursor.Should().NotBeNullOrEmpty();
        page1.Items.Should().OnlyContain(x => x.RatingAverage == null && x.ReviewCount == 0 && x.PortraitUrl == null);

        var page2 = await handler.Handle(new GetPublicDesignersQuery(page1.NextCursor, 2, null), CancellationToken.None);
        page2.Items.Select(x => x.DisplayName).Should().Equal("Carmen");
        page2.NextCursor.Should().BeNull();

        page1.Items.Select(x => x.Id).Intersect(page2.Items.Select(x => x.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Empty_ReturnsEmptyContract()
    {
        await using var db = CreateDb();
        var handler = new GetPublicDesignersQueryHandler(new UnitOfWork(db));

        var result = await handler.Handle(new GetPublicDesignersQuery(null, 20, null), CancellationToken.None);

        result.Items.Should().BeEmpty();
        result.NextCursor.Should().BeNull();
    }

    [Fact]
    public void Cursor_RoundTrip_Works()
    {
        var cursor = new DesignerCursor("Name", Guid.NewGuid());
        var token = CursorToken.Encode(cursor);
        CursorToken.TryDecode<DesignerCursor>(token, out var decoded).Should().BeTrue();
        decoded.Should().Be(cursor);
    }

    private static Designer MakeDesigner(string name, string specialization) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Email = $"{name.ToLowerInvariant()}@test.com",
        NormalizedEmail = $"{name.ToUpperInvariant()}@TEST.COM",
        PasswordHash = "hash",
        Role = Role.Designer,
        AccountStatus = AccountStatus.Active,
        Specialization = specialization,
        ExperienceYears = 2,
        CreatedAtUtc = DateTime.UtcNow
    };

    private static WriteDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<WriteDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new WriteDbContext(options);
    }
}
