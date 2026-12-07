using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence;

namespace NasijGradProject.Tests.Specifications;

public class SpecificationTests
{
    [Fact]
    public async Task GetCountAsync_AppliesCriteriaOnly_IgnoringPagingAndIncludes()
    {
        await using var db = TestDb.CreateWriteDb();
        db.Designs.AddRange(
            MakeDesign("alpha"),
            MakeDesign("beta"),
            MakeDesign("gamma"));
        await db.SaveChangesAsync();

        var spec = new Specifications<Guid, Design>(design => design.Status == DesignStatus.Active);
        spec.AddInclude(query => query.Include(design => design.Revisions));
        spec.ApplyPagination(pageIndex: 2, pageSize: 1);

        var count = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetCountAsync(spec, CancellationToken.None);

        count.Should().Be(3);
    }

    [Fact]
    public async Task GetAllAsync_AppliesPaging()
    {
        await using var db = TestDb.CreateWriteDb();
        db.Designs.AddRange(
            MakeDesign("alpha"),
            MakeDesign("beta"),
            MakeDesign("gamma"));
        await db.SaveChangesAsync();

        var spec = new Specifications<Guid, Design>(design => design.Status == DesignStatus.Active);
        spec.OrderBy(design => design.Title);
        spec.ApplyPagination(pageIndex: 2, pageSize: 1);

        var page = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetAllAsync(spec, CancellationToken.None);

        page.Select(design => design.Title).Should().Equal("beta");
    }

    [Fact]
    public async Task ExistsAsync_AppliesCriteriaOnly_IgnoringPaging()
    {
        await using var db = TestDb.CreateWriteDb();
        db.Designs.AddRange(MakeDesign("alpha"), MakeDesign("beta"));
        await db.SaveChangesAsync();

        var spec = new Specifications<Guid, Design>(design => design.Title == "beta");
        spec.ApplyPagination(pageIndex: 2, pageSize: 1);

        var exists = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .ExistsAsync(spec, CancellationToken.None);

        exists.Should().BeTrue();
    }

    [Fact]
    public async Task BuildQuery_AppliesCriteriaAndOrdering_ButNeverPaging()
    {
        await using var db = TestDb.CreateWriteDb();
        db.Designs.AddRange(
            MakeDesign("alpha"),
            MakeDesign("beta"),
            MakeDesign("gamma"));
        await db.SaveChangesAsync();

        var spec = new Specifications<Guid, Design>(design => design.Status == DesignStatus.Active);
        spec.OrderBy(design => design.Title);
        spec.ApplyPagination(pageIndex: 2, pageSize: 1);

        var rows = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .BuildQuery(spec)
            .ToListAsync();

        rows.Select(design => design.Title).Should().Equal("alpha", "beta", "gamma");
    }

    [Fact]
    public async Task GetAsync_AppliesIncludes_ButNeverPaging()
    {
        await using var db = TestDb.CreateWriteDb();
        var design = MakeDesign("alpha");
        db.Designs.Add(design);
        db.DesignRevisions.Add(MakeRevision(design.Id, 1));
        await db.SaveChangesAsync();

        var spec = new Specifications<Guid, Design>(entity => entity.Id == design.Id);
        spec.AddInclude(query => query.Include(entity => entity.Revisions));
        // A page window that would exclude the row if it were (incorrectly) applied.
        spec.ApplyPagination(pageIndex: 5, pageSize: 10);

        var loaded = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetAsync(spec, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Revisions.Should().ContainSingle();
    }

    [Fact]
    public async Task GetFirstOrDefaultAsync_NeverAppliesPagingOrIncludes()
    {
        await using var db = TestDb.CreateWriteDb();
        var design = MakeDesign("alpha");
        db.Designs.Add(design);
        db.DesignRevisions.Add(MakeRevision(design.Id, 1));
        await db.SaveChangesAsync();

        var spec = new Specifications<Guid, Design>(entity => entity.Id == design.Id);
        spec.AddInclude(query => query.Include(entity => entity.Revisions));
        spec.ApplyPagination(pageIndex: 5, pageSize: 10);

        var loaded = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetFirstOrDefaultAsync(spec, CancellationToken.None);

        // Returns the row even though the page window would exclude it...
        loaded.Should().NotBeNull();
        // ...and stays lightweight: no eager loading.
        loaded!.Revisions.Should().BeEmpty();

        // The distinction with GetAsync is exactly the include behaviour.
        var withIncludes = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetAsync(spec, CancellationToken.None);
        withIncludes!.Revisions.Should().ContainSingle();
    }

    [Fact]
    public async Task GetByIdAsync_Works_AndNeverPages()
    {
        await using var db = TestDb.CreateWriteDb();
        var design = MakeDesign("alpha");
        db.Designs.Add(design);
        await db.SaveChangesAsync();

        var loaded = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetByIdAsync(design.Id, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Title.Should().Be("alpha");
    }

    [Fact]
    public async Task Ordering_AppliesEveryStep_ForDeterministicOrder()
    {
        await using var db = TestDb.CreateWriteDb();
        var timestamp = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var first = MakeDesign("same", timestamp);
        var second = MakeDesign("same", timestamp);
        var third = MakeDesign("same", timestamp);
        db.Designs.AddRange(first, second, third);
        await db.SaveChangesAsync();

        var expected = new[] { first, second, third }
            .OrderBy(design => design.Title)
            .ThenByDescending(design => design.Id)
            .Select(design => design.Id)
            .ToList();

        var spec = new Specifications<Guid, Design>();
        spec.OrderBy(design => design.Title).ThenByDescending(design => design.Id);

        var rows = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetAllAsync(spec, CancellationToken.None);

        rows.Select(design => design.Id).Should().Equal(expected);
    }

    [Fact]
    public async Task And_CombinesCriteria_WithoutMutatingOperands()
    {
        await using var db = TestDb.CreateWriteDb();
        db.Designs.AddRange(
            MakeDesign("alpha", status: DesignStatus.Active),
            MakeDesign("beta", status: DesignStatus.Draft));
        await db.SaveChangesAsync();

        var active = new Specifications<Guid, Design>(design => design.Status == DesignStatus.Active);
        var namedBeta = new Specifications<Guid, Design>(design => design.Title == "beta");

        var combined = active.And(namedBeta);

        combined.Should().NotBeSameAs(active);
        combined.Should().NotBeSameAs(namedBeta);

        var repository = new UnitOfWork(db).GetRepository<Guid, Design>();

        (await repository.GetAllAsync(combined, CancellationToken.None)).Should().BeEmpty();
        // The original specification is untouched.
        (await repository.GetAllAsync(active, CancellationToken.None)).Should().ContainSingle();
    }

    [Fact]
    public async Task Or_CombinesCriteria_WithoutMutatingOperands()
    {
        await using var db = TestDb.CreateWriteDb();
        db.Designs.AddRange(
            MakeDesign("alpha", status: DesignStatus.Active),
            MakeDesign("beta", status: DesignStatus.Draft),
            MakeDesign("gamma", status: DesignStatus.Archived));
        await db.SaveChangesAsync();

        var active = new Specifications<Guid, Design>(design => design.Status == DesignStatus.Active);
        var archived = new Specifications<Guid, Design>(design => design.Status == DesignStatus.Archived);

        var combined = active.Or(archived);

        var titles = (await new UnitOfWork(db).GetRepository<Guid, Design>()
                .GetAllAsync(combined, CancellationToken.None))
            .Select(design => design.Title)
            .OrderBy(title => title)
            .ToList();

        titles.Should().Equal("alpha", "gamma");
        (await new UnitOfWork(db).GetRepository<Guid, Design>()
                .GetAllAsync(active, CancellationToken.None))
            .Should().ContainSingle();
    }

    [Fact]
    public async Task Composition_KeepsIncludesAndOrdering_ButOnlyLeftPaging()
    {
        await using var db = TestDb.CreateWriteDb();
        var design = MakeDesign("alpha");
        db.Designs.Add(design);
        db.DesignRevisions.Add(MakeRevision(design.Id, 1));
        await db.SaveChangesAsync();

        var left = new Specifications<Guid, Design>(entity => entity.Id == design.Id);
        left.AddInclude(query => query.Include(entity => entity.Revisions));
        left.OrderBy(entity => entity.Title);
        left.ApplyPagination(pageIndex: 1, pageSize: 1);

        var right = new Specifications<Guid, Design>(entity => entity.Status == DesignStatus.Active);
        right.ApplyPagination(pageIndex: 3, pageSize: 5);

        var combined = left.And(right);
        combined.IsPaginated.Should().BeTrue();
        combined.Skip.Should().Be(0);
        combined.Take.Should().Be(1);
        combined.IncludeActions.Should().HaveCount(1);
        combined.OrderDescriptors.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAsync_SupportsNestedIncludes()
    {
        await using var db = TestDb.CreateWriteDb();
        var design = MakeDesign("alpha");
        var revision = MakeRevision(design.Id, 1);
        db.Designs.Add(design);
        db.DesignRevisions.Add(revision);
        db.TechPacks.Add(new TechPack
        {
            DesignRevisionId = revision.Id,
            DesignRevision = revision,
            StyleId = "NSJ-1",
            Status = "ok"
        });
        await db.SaveChangesAsync();

        var spec = new Specifications<Guid, Design>(entity => entity.Id == design.Id);
        spec.AddInclude(query => query
            .Include(entity => entity.Revisions)
            .ThenInclude(rev => rev.TechPacks));

        var loaded = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetAsync(spec, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Revisions.Should().ContainSingle();
        loaded.Revisions.Single().TechPacks.Should().ContainSingle();
    }

    [Fact]
    public async Task Delete_EntityAlreadyMaterialised_RemovesWithoutLookup()
    {
        await using var db = TestDb.CreateWriteDb();
        var design = MakeDesign("alpha");
        db.Designs.Add(design);
        await db.SaveChangesAsync();

        // Detach so a tracked-instance shortcut cannot be the reason it works.
        db.ChangeTracker.Clear();

        var unitOfWork = new UnitOfWork(db);
        unitOfWork.GetRepository<Guid, Design>().Delete(design);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        (await db.Designs.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_ForUnknownKey()
    {
        await using var db = TestDb.CreateWriteDb();
        db.Designs.Add(MakeDesign("alpha"));
        await db.SaveChangesAsync();

        var loaded = await new UnitOfWork(db).GetRepository<Guid, Design>()
            .GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        loaded.Should().BeNull();
    }

    private static Design MakeDesign(
        string title,
        DateTime? createdAtUtc = null,
        DesignStatus status = DesignStatus.Active) => new()
    {
        DesignerId = Guid.NewGuid(),
        Title = title,
        Status = status,
        CreatedAtUtc = createdAtUtc ?? DateTime.UtcNow
    };

    private static DesignRevision MakeRevision(Guid designId, int revisionNumber) => new()
    {
        DesignId = designId,
        RevisionNumber = revisionNumber,
        SpecJson = "{}"
    };
}
