using System.Text.Json.Nodes;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.API.Controllers;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Features.Designs.Commands.AddDesignRevision;
using NasijGradProject.Application.Features.Designs.Commands.ArchiveDesign;
using NasijGradProject.Application.Features.Designs.Commands.CreateDesign;
using NasijGradProject.Application.Features.Designs.Commands.GenerateFabricEstimate;
using NasijGradProject.Application.Features.Designs.Commands.GenerateTechPack;
using NasijGradProject.Application.Features.Designs.Commands.UpdateDesign;
using NasijGradProject.Application.Features.Designs.Queries.GetDesign;
using NasijGradProject.Application.Features.Designs.Queries.GetDesigns;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;
using NasijGradProject.Infrastructure.Persistence;
using NSubstitute;

namespace NasijGradProject.Tests.Designs;

public class DesignTests
{
    private static readonly Guid DesignerId = Guid.NewGuid();
    private static readonly Guid OtherDesignerId = Guid.NewGuid();

    [Fact]
    public async Task CreateDesign_WithSpec_CreatesFirstRevisionAndSetsCurrent()
    {
        await using var db = TestDb.CreateWriteDb();
        var handler = new CreateDesignCommandHandler(new UnitOfWork(db));

        var result = await handler.Handle(
            new CreateDesignCommand(
                DesignerId,
                "  Evening gown  ",
                "  Silk  ",
                new GarmentSpec { GarmentType = "dress", FabricColor = "#112233" },
                "First pass",
                "/api/v1/ai/media/outputs/front.png",
                null,
                null,
                null,
                "/api/v1/ai/media/outputs/flat.png",
                null),
            CancellationToken.None);

        result.Title.Should().Be("Evening gown");
        result.Description.Should().Be("Silk");
        result.Status.Should().Be(DesignStatus.Active);
        result.RevisionCount.Should().Be(1);
        result.CurrentRevisionId.Should().NotBeNull();
        result.CurrentRevision.Should().NotBeNull();
        result.CurrentRevision!.Spec.GarmentType.Should().Be("dress");
        result.CurrentRevision.FrontEditorialFlatUrl.Should().Be("/api/v1/ai/media/outputs/flat.png");

        var stored = await db.Designs.SingleAsync();
        stored.DesignerId.Should().Be(DesignerId);
        stored.CurrentRevisionId.Should().Be(result.CurrentRevisionId);
        (await db.DesignRevisions.SingleAsync()).SpecJson.Should().Contain("\"garment_type\":\"dress\"");
    }

    [Fact]
    public async Task CreateDesign_WithoutSpec_LeavesNoRevision()
    {
        await using var db = TestDb.CreateWriteDb();
        var handler = new CreateDesignCommandHandler(new UnitOfWork(db));

        var result = await handler.Handle(
            new CreateDesignCommand(DesignerId, "Untitled", null, null, null, null, null, null, null, null, null),
            CancellationToken.None);

        result.RevisionCount.Should().Be(0);
        result.CurrentRevisionId.Should().BeNull();
        result.CurrentRevision.Should().BeNull();
        (await db.DesignRevisions.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task AddRevision_IncrementsNumberAndMovesCurrent()
    {
        await using var db = TestDb.CreateWriteDb();
        var created = await CreateDesignAsync(db);

        var handler = new AddDesignRevisionCommandHandler(new UnitOfWork(db));
        var result = await handler.Handle(
            new AddDesignRevisionCommand(
                DesignerId,
                created.Id,
                new GarmentSpec { GarmentType = "blazer" },
                "Slimmer lapel",
                "make it tailored",
                "cad-delta",
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);

        result.RevisionNumber.Should().Be(2);
        result.Spec.GarmentType.Should().Be("blazer");

        var design = await db.Designs.SingleAsync();
        design.CurrentRevisionId.Should().Be(result.Id);
        (await db.DesignRevisions.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task AddRevision_ArchivedDesign_ThrowsConflict()
    {
        await using var db = TestDb.CreateWriteDb();
        var created = await CreateDesignAsync(db);
        var design = await db.Designs.SingleAsync();
        design.Status = DesignStatus.Archived;
        await db.SaveChangesAsync();

        var handler = new AddDesignRevisionCommandHandler(new UnitOfWork(db));
        var act = () => handler.Handle(
            new AddDesignRevisionCommand(
                DesignerId, created.Id, new GarmentSpec(), null, null, null,
                null, null, null, null, null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>()
            .Where(ex => ex.Code == ErrorCodes.DesignArchived);
    }

    [Fact]
    public async Task GetDesign_OtherDesigner_ThrowsNotFound()
    {
        await using var db = TestDb.CreateWriteDb();
        var created = await CreateDesignAsync(db);

        var handler = new GetDesignQueryHandler(new UnitOfWork(db));
        var act = () => handler.Handle(new GetDesignQuery(OtherDesignerId, created.Id), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>()
            .Where(ex => ex.Code == ErrorCodes.DesignNotFound);
    }

    [Fact]
    public async Task UpdateDesign_ChangesTitleDescriptionAndStatus()
    {
        await using var db = TestDb.CreateWriteDb();
        var created = await CreateDesignAsync(db);

        var handler = new UpdateDesignCommandHandler(new UnitOfWork(db));
        var result = await handler.Handle(
            new UpdateDesignCommand(DesignerId, created.Id, "  Renamed  ", " ", DesignStatus.Draft),
            CancellationToken.None);

        result.Title.Should().Be("Renamed");
        result.Description.Should().BeNull();
        result.Status.Should().Be(DesignStatus.Draft);
    }

    [Fact]
    public async Task ArchiveDesign_SetsArchived()
    {
        await using var db = TestDb.CreateWriteDb();
        var created = await CreateDesignAsync(db);

        var handler = new ArchiveDesignCommandHandler(new UnitOfWork(db));
        var result = await handler.Handle(new ArchiveDesignCommand(DesignerId, created.Id), CancellationToken.None);

        result.Status.Should().Be(DesignStatus.Archived);
        (await db.Designs.SingleAsync()).Status.Should().Be(DesignStatus.Archived);
    }

    [Fact]
    public async Task GetDesigns_FiltersByDesignerAndSearch()
    {
        await using var db = TestDb.CreateWriteDb();
        await CreateDesignAsync(db, "Evening gown");
        await CreateDesignAsync(db, "Summer shirt");
        await CreateDesignAsync(db, "Other designer coat", OtherDesignerId);

        var handler = new GetDesignsQueryHandler(new UnitOfWork(db));
        var result = await handler.Handle(
            new GetDesignsQuery(DesignerId, "gown", null, 1, 20),
            CancellationToken.None);

        result.TotalCount.Should().Be(1);
        result.Data.Single().Title.Should().Be("Evening gown");
    }

    [Fact]
    public async Task GenerateTechPack_PersistsExtractedFieldsFromUpstream()
    {
        await using var db = TestDb.CreateWriteDb();
        var created = await CreateDesignAsync(db);

        var client = Substitute.For<INasijAiClient>();
        client.GenerateTechPackAsync(Arg.Any<TechPackInput>(), Arg.Any<CancellationToken>())
            .Returns(new JsonObject
            {
                ["status"] = "ok",
                ["styleId"] = "NSJ-DRS-L-0001",
                ["htmlUrl"] = "/api/v1/ai/media/outputs/tech_pack.html",
                ["pdfUrl"] = "/api/v1/ai/media/outputs/tech_pack.pdf",
                ["svgUrl"] = "/api/v1/ai/media/outputs/tech_pack.svg",
                ["imageUrl"] = "/api/v1/ai/media/outputs/flat.png",
                ["bom"] = new JsonArray()
            });

        var handler = new GenerateDesignTechPackCommandHandler(new UnitOfWork(db), client);
        var result = await handler.Handle(
            new GenerateDesignTechPackCommand(
                DesignerId,
                created.Id,
                created.CurrentRevisionId!.Value,
                null),
            CancellationToken.None);

        result.StyleId.Should().Be("NSJ-DRS-L-0001");
        result.Status.Should().Be("ok");
        result.HtmlUrl.Should().Be("/api/v1/ai/media/outputs/tech_pack.html");
        result.DesignId.Should().Be(created.Id);
        result.Response["bom"].Should().NotBeNull();

        var stored = await db.TechPacks.SingleAsync();
        stored.StyleId.Should().Be("NSJ-DRS-L-0001");
        stored.ResponseJson.Should().Contain("tech_pack.pdf");

        await client.Received(1).GenerateTechPackAsync(
            Arg.Is<TechPackInput>(input =>
                input.Spec.GarmentType == "dress" &&
                input.EditorialFlatUrl == "/api/v1/ai/media/outputs/flat.png"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GenerateFabricEstimate_PersistsMetrics()
    {
        await using var db = TestDb.CreateWriteDb();
        var created = await CreateDesignAsync(db);

        var client = Substitute.For<INasijAiClient>();
        client.EstimateFabricAsync(Arg.Any<GarmentSpec>(), Arg.Any<CancellationToken>())
            .Returns(new JsonObject
            {
                ["netMeters"] = 2.04,
                ["wastagePercent"] = 12,
                ["totalMeters"] = 2.28,
                ["estimatedWeightG"] = 449,
                ["fabricWidthCm"] = 150,
                ["fabricGsm"] = 220
            });

        var handler = new GenerateDesignFabricEstimateCommandHandler(new UnitOfWork(db), client);
        var result = await handler.Handle(
            new GenerateDesignFabricEstimateCommand(
                DesignerId,
                created.Id,
                created.CurrentRevisionId!.Value),
            CancellationToken.None);

        result.NetMeters.Should().Be(2.04);
        result.TotalMeters.Should().Be(2.28);
        result.EstimatedWeightG.Should().Be(449);
        result.FabricGsm.Should().Be(220);

        var stored = await db.FabricEstimates.SingleAsync();
        stored.NetMeters.Should().Be(2.04);
        stored.ResponseJson.Should().Contain("wastagePercent");
    }

    [Fact]
    public void DesignsController_RequiresDesignerPolicy()
    {
        typeof(DesignsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .Should().Contain(attribute => attribute.Policy == "DesignerOnly");
    }

    private static async Task<Application.Common.Models.Designs.DesignResponse> CreateDesignAsync(
        Infrastructure.Persistence.Write.WriteDbContext db,
        string title = "Evening gown",
        Guid? designerId = null)
    {
        var handler = new CreateDesignCommandHandler(new UnitOfWork(db));
        return await handler.Handle(
            new CreateDesignCommand(
                designerId ?? DesignerId,
                title,
                null,
                new GarmentSpec { GarmentType = "dress" },
                null,
                null,
                null,
                null,
                null,
                "/api/v1/ai/media/outputs/flat.png",
                null),
            CancellationToken.None);
    }
}
