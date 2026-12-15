using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Tests;

public class GetCustomerHomeQueryHandlerTests
{
    [Fact]
    public async Task Handle_NewCustomer_ReturnsContractSafeEmptyState()
    {
        await using var db = CreateDb();
        var handler = new GetCustomerHomeQueryHandler(new UnitOfWork(db));

        var result = await handler.Handle(new GetCustomerHomeQuery(Guid.NewGuid()), CancellationToken.None);

        result.UnreadNotificationCount.Should().Be(0);
        result.FeaturedGarments.Should().BeEmpty();
        result.ContinueProject.Should().BeNull();
        result.Designers.Should().BeEmpty();
        result.Categories.Should().BeEmpty();
        result.Creations.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ReturnsActiveDesignersAndValidHttpsCreationsOnly()
    {
        await using var db = CreateDb();
        var activeDesigner = new Designer
        {
            Id = Guid.NewGuid(),
            Name = "Laila Ahmed",
            Email = "laila@test.com",
            NormalizedEmail = "LAILA@TEST.COM",
            PasswordHash = "hash",
            Role = Role.Designer,
            AccountStatus = AccountStatus.Active,
            Specialization = "Contemporary, Custom wear",
            ExperienceYears = 3,
            CreatedAtUtc = DateTime.UtcNow
        };
        var inactiveDesigner = new Designer
        {
            Id = Guid.NewGuid(),
            Name = "Inactive",
            Email = "inactive@test.com",
            NormalizedEmail = "INACTIVE@TEST.COM",
            PasswordHash = "hash",
            Role = Role.Designer,
            AccountStatus = AccountStatus.Suspended,
            Specialization = "Streetwear",
            ExperienceYears = 1,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Users.AddRange(activeDesigner, inactiveDesigner);
        db.PortfolioItems.AddRange(
            new PortfolioItem
            {
                Id = Guid.NewGuid(),
                DesignerId = activeDesigner.Id,
                ItemNumber = "P-1",
                Title = "Valid",
                FilePath = "https://cdn.example.org/valid.jpg",
                CreatedAtUtc = DateTime.UtcNow
            },
            new PortfolioItem
            {
                Id = Guid.NewGuid(),
                DesignerId = activeDesigner.Id,
                ItemNumber = "P-2",
                Title = "Invalid path",
                FilePath = "/local/path.jpg",
                CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1)
            },
            new PortfolioItem
            {
                Id = Guid.NewGuid(),
                DesignerId = inactiveDesigner.Id,
                ItemNumber = "P-3",
                Title = "Inactive designer",
                FilePath = "https://cdn.example.org/inactive.jpg",
                CreatedAtUtc = DateTime.UtcNow.AddMinutes(-2)
            });
        await db.SaveChangesAsync();

        var handler = new GetCustomerHomeQueryHandler(new UnitOfWork(db));
        var result = await handler.Handle(new GetCustomerHomeQuery(Guid.NewGuid()), CancellationToken.None);

        result.UnreadNotificationCount.Should().Be(0);
        result.FeaturedGarments.Should().BeEmpty();
        result.Categories.Should().BeEmpty();
        result.ContinueProject.Should().BeNull();

        result.Designers.Should().ContainSingle();
        var designer = result.Designers.Single();
        designer.DisplayName.Should().Be("Laila Ahmed");
        designer.PortraitUrl.Should().BeNull();
        designer.Specialties.Should().Equal("Contemporary", "Custom wear");
        designer.RatingAverage.Should().BeNull();
        designer.ReviewCount.Should().Be(0);

        result.Creations.Should().ContainSingle();
        var creation = result.Creations.Single();
        creation.Title.Should().Be("Valid");
        creation.CoverUrl.Should().Be("https://cdn.example.org/valid.jpg");
        creation.DesignerId.Should().Be(activeDesigner.Id.ToString());
        creation.DesignerName.Should().Be("Laila Ahmed");
    }

    private static WriteDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<WriteDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new WriteDbContext(options);
    }
}
