using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Pagination;
using NasijGradProject.Application.Features.Creations.Queries.GetPublicCreations;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Tests;

public class GetPublicCreationsQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsStablePagedCreations_AndSkipsInvalidUrls()
    {
        await using var db = CreateDb();
        var designer = MakeDesigner("Laila");
        db.Users.Add(designer);

        var now = DateTime.UtcNow;
        db.PortfolioItems.AddRange(
            MakeItem(designer.Id, "C1", "https://cdn.example.org/c1.jpg", now.AddMinutes(-1)),
            MakeItem(designer.Id, "C2", "http://insecure.example.org/c2.jpg", now.AddMinutes(-2)), // invalid (not https)
            MakeItem(designer.Id, "C3", "https://cdn.example.org/c3.jpg", now.AddMinutes(-3)),
            MakeItem(designer.Id, "C4", "/local/c4.jpg", now.AddMinutes(-4)), // invalid
            MakeItem(designer.Id, "C5", "https://cdn.example.org/c5.jpg", now.AddMinutes(-5)));
        await db.SaveChangesAsync();

        var handler = new GetPublicCreationsQueryHandler(new UnitOfWork(db));

        var page1 = await handler.Handle(new GetPublicCreationsQuery(null, 2, null), CancellationToken.None);
        page1.Items.Select(x => x.Title).Should().Equal("C1", "C3");
        page1.Items.Should().OnlyContain(x => x.CoverUrl.StartsWith("https://"));
        page1.NextCursor.Should().NotBeNullOrEmpty();

        var page2 = await handler.Handle(new GetPublicCreationsQuery(page1.NextCursor, 2, null), CancellationToken.None);
        page2.Items.Select(x => x.Title).Should().Equal("C5");
        page2.NextCursor.Should().BeNull();

        page1.Items.Select(x => x.Id).Intersect(page2.Items.Select(x => x.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Empty_ReturnsEmptyContract()
    {
        await using var db = CreateDb();
        var handler = new GetPublicCreationsQueryHandler(new UnitOfWork(db));

        var result = await handler.Handle(new GetPublicCreationsQuery(null, 20, null), CancellationToken.None);

        result.Items.Should().BeEmpty();
        result.NextCursor.Should().BeNull();
    }

    [Fact]
    public void Cursor_RoundTrip_Works()
    {
        var cursor = new CreationCursor(DateTime.UtcNow, Guid.NewGuid());
        var token = CursorToken.Encode(cursor);
        CursorToken.TryDecode<CreationCursor>(token, out var decoded).Should().BeTrue();
        decoded.Should().NotBeNull();
        decoded!.Id.Should().Be(cursor.Id);
    }

    private static Designer MakeDesigner(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Email = $"{name.ToLowerInvariant()}@test.com",
        NormalizedEmail = $"{name.ToUpperInvariant()}@TEST.COM",
        PasswordHash = "hash",
        Role = Role.Designer,
        AccountStatus = AccountStatus.Active,
        Specialization = "Contemporary",
        ExperienceYears = 2,
        CreatedAtUtc = DateTime.UtcNow
    };

    private static PortfolioItem MakeItem(Guid designerId, string title, string filePath, DateTime createdAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        DesignerId = designerId,
        ItemNumber = Guid.NewGuid().ToString("N"),
        Title = title,
        FilePath = filePath,
        CreatedAtUtc = createdAtUtc
    };

    private static WriteDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<WriteDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new WriteDbContext(options);
    }
}
