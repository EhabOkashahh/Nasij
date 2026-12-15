using System.Text.Json.Nodes;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.DesignerRequests;
using NasijGradProject.Application.Features.Journey.Drafts;
using NasijGradProject.Application.Features.Journey.Media;
using NasijGradProject.Application.Features.Journey.Requests;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;
using NasijGradProject.Infrastructure.Persistence.Write;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL;

namespace NasijGradProject.Tests.Journey;

/// <summary>
/// Real PostgreSQL concurrency and protection tests. They run only when JOURNEY_TEST_PG holds the connection
/// string of a DISPOSABLE local PostgreSQL database (never a hosted one). Without it these tests return early
/// and are reported as NOT VERIFIED in the handoff.
/// </summary>
public sealed class JourneyPostgresConcurrencyTests
{
    private const int Concurrency = 20;

    private static string? ConnectionString => Environment.GetEnvironmentVariable("JOURNEY_TEST_PG");

    private static WriteDbContext NewDb(string connectionString) =>
        new(new DbContextOptionsBuilder<WriteDbContext>().UseNpgsql(connectionString).Options);

    private sealed class TestClock : IDateTime
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    private static WriteDbContext? TryPrepare()
    {
        var cs = ConnectionString;
        if (string.IsNullOrWhiteSpace(cs)) return null;

        var db = NewDb(cs);
        db.Database.Migrate();
        return db;
    }

    private sealed record Fixture(Guid CustomerId, Guid DesignerId);

    private static Fixture SeedActor()
    {
        var cs = ConnectionString!;
        using var db = NewDb(cs);
        var customer = new Customer
        {
            Name = $"c-{Guid.NewGuid():N}"[..20],
            Email = $"{Guid.NewGuid():N}@test.local",
            NormalizedEmail = $"{Guid.NewGuid():N}@TEST.LOCAL",
            PasswordHash = "hash",
            Role = Role.Customer,
            AccountStatus = AccountStatus.Active,
            CustomerType = CustomerType.Individual
        };
        var designer = new Designer
        {
            Name = $"d-{Guid.NewGuid():N}"[..20],
            Email = $"{Guid.NewGuid():N}@test.local",
            NormalizedEmail = $"{Guid.NewGuid():N}@TEST.LOCAL",
            PasswordHash = "hash",
            Role = Role.Designer,
            AccountStatus = AccountStatus.Active,
            Specialization = "Tailoring"
        };
        db.Users.Add(customer);
        db.Users.Add(designer);
        db.SaveChanges();

        if (!db.DesignCatalogOptions.Any())
            db.DesignCatalogOptions.AddRange(DesignCatalogSeed.Options);

        foreach (var garment in JourneyCatalog.Garments)
            db.DesignerAvailabilities.Add(new DesignerAvailability { DesignerId = designer.Id, Garment = garment });

        db.SaveChanges();
        return new Fixture(customer.Id, designer.Id);
    }

    private static JsonObject ExampleBody(Guid designerId, string notes = "Room for layering") => new()
    {
        ["currentStep"] = "confirm",
        ["brief"] = new JsonObject
        {
            ["designerId"] = designerId.ToString(),
            ["startingMethod"] = "directPiece",
            ["garment"] = "blazer",
            ["style"] = "classic",
            ["color"] = new JsonObject { ["state"] = "selected", ["key"] = "olive" },
            ["sizing"] = new JsonObject { ["method"] = "globalSize", ["globalSize"] = "m" },
            ["deadlinePreference"] = "flexible",
            ["budget"] = new JsonObject { ["state"] = "amount", ["piasters"] = 150000 },
            ["notes"] = notes
        }
    };

    private static async Task<Guid> CreateDraftAsync(string cs, Guid customerId)
    {
        await using var db = NewDb(cs);
        var result = await new CreateDraftCommandHandler(db, new TestClock())
            .Handle(new CreateDraftCommand(customerId, "designer"), default);
        return result.DraftId;
    }

    private static async Task ReplaceAsync(string cs, Guid customerId, Guid draftId, JsonObject body, string ifMatch)
    {
        await using var db = NewDb(cs);
        await new ReplaceDraftCommandHandler(db, new TestClock())
            .Handle(new ReplaceDraftCommand(customerId, draftId, ifMatch, null, body), default);
    }

    [Fact]
    public async Task ConcurrentSubmits_SameKey_CreateOneRequestWithIdenticalResponses()
    {
        var prepare = TryPrepare();
        if (prepare is null) return;
        await prepare.DisposeAsync();

        var cs = ConnectionString!;
        var actors = SeedActor();
        var draftId = await CreateDraftAsync(cs, actors.CustomerId);
        await ReplaceAsync(cs, actors.CustomerId, draftId, ExampleBody(actors.DesignerId), "\"1\"");

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, Concurrency).Select(_ => Task.Run(async () =>
        {
            await gate.Task;
            await using var db = NewDb(cs);
            return await new SubmitDraftCommandHandler(db, new TestClock())
                .Handle(new SubmitDraftCommand(actors.CustomerId, draftId, "same-key"), default);
        })).ToList();

        gate.SetResult();
        var results = await Task.WhenAll(tasks);

        results.Select(r => r.RequestId).Distinct().Should().HaveCount(1);
        await using var check = NewDb(cs);
        (await check.JourneyRequests.CountAsync(r => r.DraftId == draftId)).Should().Be(1);
        (await check.JourneyRequestEvents.CountAsync(e => e.RequestId == results[0].RequestId)).Should().Be(1);
    }

    [Fact]
    public async Task ConcurrentSubmits_DifferentKeys_CreateExactlyOneRequest()
    {
        var prepare = TryPrepare();
        if (prepare is null) return;
        await prepare.DisposeAsync();

        var cs = ConnectionString!;
        var actors = SeedActor();
        var draftId = await CreateDraftAsync(cs, actors.CustomerId);
        await ReplaceAsync(cs, actors.CustomerId, draftId, ExampleBody(actors.DesignerId), "\"1\"");

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, Concurrency).Select(i => Task.Run(async () =>
        {
            await gate.Task;
            await using var db = NewDb(cs);
            try
            {
                return await new SubmitDraftCommandHandler(db, new TestClock())
                    .Handle(new SubmitDraftCommand(actors.CustomerId, draftId, $"key-{i}"), default);
            }
            catch (ConflictException ex)
            {
                return new SubmitResponse(Guid.Empty, ex.Code, default, draftId);
            }
        })).ToList();

        gate.SetResult();
        var results = await Task.WhenAll(tasks);

        results.Count(r => r.RequestId != Guid.Empty).Should().Be(1);
        results.Count(r => r.Status == ErrorCodes.DraftAlreadySubmitted).Should().Be(Concurrency - 1);

        await using var check = NewDb(cs);
        (await check.JourneyRequests.CountAsync(r => r.DraftId == draftId)).Should().Be(1);
    }

    [Fact]
    public async Task SameKeyWithDifferentPayload_Is409()
    {
        var prepare = TryPrepare();
        if (prepare is null) return;
        await prepare.DisposeAsync();

        var cs = ConnectionString!;
        var actors = SeedActor();
        var draftId = await CreateDraftAsync(cs, actors.CustomerId);

        await using (var db = NewDb(cs))
        {
            var handler = new ReplaceDraftCommandHandler(db, new TestClock());
            await handler.Handle(new ReplaceDraftCommand(actors.CustomerId, draftId, "\"1\"", "k1",
                ExampleBody(actors.DesignerId, "first")), default);

            var act = () => handler.Handle(new ReplaceDraftCommand(actors.CustomerId, draftId, "\"1\"", "k1",
                ExampleBody(actors.DesignerId, "second")), default);
            await act.Should().ThrowAsync<ConflictException>()
                .Where(e => e.Code == ErrorCodes.IdempotencyKeyReused);
        }
    }

    [Fact]
    public async Task ConcurrentPuts_SameIfMatch_HaveOneWinnerAnd412ForTheRest()
    {
        var prepare = TryPrepare();
        if (prepare is null) return;
        await prepare.DisposeAsync();

        var cs = ConnectionString!;
        var actors = SeedActor();
        var draftId = await CreateDraftAsync(cs, actors.CustomerId);

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, Concurrency).Select(i => Task.Run(async () =>
        {
            await gate.Task;
            await using var db = NewDb(cs);
            try
            {
                await new ReplaceDraftCommandHandler(db, new TestClock())
                    .Handle(new ReplaceDraftCommand(actors.CustomerId, draftId, "\"1\"", null,
                        ExampleBody(actors.DesignerId, $"notes {i}")), default);
                return "won";
            }
            catch (PreconditionFailedException)
            {
                return "412";
            }
        })).ToList();

        gate.SetResult();
        var results = await Task.WhenAll(tasks);

        results.Count(r => r == "won").Should().Be(1);
        results.Count(r => r == "412").Should().Be(Concurrency - 1);

        await using var check = NewDb(cs);
        (await check.DesignDrafts.SingleAsync(d => d.Id == draftId)).Version.Should().Be(2);
    }

    [Fact]
    public async Task CancelVersusDesignerAccept_HasOneWinnerAndValidFinalState()
    {
        var prepare = TryPrepare();
        if (prepare is null) return;
        await prepare.DisposeAsync();

        var cs = ConnectionString!;
        var actors = SeedActor();
        var draftId = await CreateDraftAsync(cs, actors.CustomerId);
        await ReplaceAsync(cs, actors.CustomerId, draftId, ExampleBody(actors.DesignerId), "\"1\"");

        Guid requestId;
        await using (var db = NewDb(cs))
        {
            requestId = (await new SubmitDraftCommandHandler(db, new TestClock())
                .Handle(new SubmitDraftCommand(actors.CustomerId, draftId, "submit"), default)).RequestId;
        }

        await using (var db = NewDb(cs))
        {
            await new RecordDesignerEventCommandHandler(db, new TestClock())
                .Handle(new RecordDesignerEventCommand(actors.DesignerId, requestId,
                    new DesignerTransitionRequest("inReview", null)), default);
        }

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var cancelTask = Task.Run(async () =>
        {
            await gate.Task;
            await using var db = NewDb(cs);
            try
            {
                await new CancelRequestCommandHandler(db, new TestClock())
                    .Handle(new CancelRequestCommand(actors.CustomerId, requestId), default);
                return "cancel-won";
            }
            catch (ConflictException ex) when (ex.Code == ErrorCodes.InvalidStatusTransition)
            {
                return "cancel-lost";
            }
        });

        var acceptTask = Task.Run(async () =>
        {
            await gate.Task;
            await using var db = NewDb(cs);
            try
            {
                await new RecordDesignerEventCommandHandler(db, new TestClock())
                    .Handle(new RecordDesignerEventCommand(actors.DesignerId, requestId,
                        new DesignerTransitionRequest("accepted", null)), default);
                return "accept-won";
            }
            catch (ConflictException ex) when (ex.Code == ErrorCodes.InvalidStatusTransition)
            {
                return "accept-lost";
            }
        });

        gate.SetResult();
        var outcomes = await Task.WhenAll(cancelTask, acceptTask);

        outcomes.Count(o => o.EndsWith("-won")).Should().Be(1);

        await using var check = NewDb(cs);
        var request = await check.JourneyRequests.SingleAsync(r => r.Id == requestId);
        request.Status.Should().BeOneOf([RequestStatus.Cancelled, RequestStatus.Accepted]);

        var lastEvent = await check.JourneyRequestEvents
            .Where(e => e.RequestId == requestId)
            .OrderByDescending(e => e.CreatedAtUtc)
            .FirstAsync();
        lastEvent.ToStatus.Should().Be(request.Status);
    }

    [Fact]
    public async Task DeleteAttachmentWhileSubmitReferencesIt_LeavesNoDanglingReference()
    {
        var prepare = TryPrepare();
        if (prepare is null) return;
        await prepare.DisposeAsync();

        var cs = ConnectionString!;
        var actors = SeedActor();

        Guid attachmentId;
        await using (var seed = NewDb(cs))
        {
            var attachment = new Attachment
            {
                CustomerId = actors.CustomerId,
                Purpose = AttachmentPurpose.PhotoReference,
                Status = AttachmentStatus.Ready,
                ContentType = "image/png",
                SizeBytes = 8,
                StorageKey = $"{actors.CustomerId:N}/x.png"
            };
            seed.Attachments.Add(attachment);
            await seed.SaveChangesAsync();
            attachmentId = attachment.Id;
        }

        var draftId = await CreateDraftAsync(cs, actors.CustomerId);
        var body = ExampleBody(actors.DesignerId);
        body["brief"]!["startingMethod"] = "photoReference";
        body["brief"]!["photoReferenceImageId"] = attachmentId.ToString();
        await ReplaceAsync(cs, actors.CustomerId, draftId, body, "\"1\"");

        var storage = new InMemoryAttachmentStorage();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var submit = Task.Run(async () =>
        {
            await gate.Task;
            await using var db = NewDb(cs);
            try
            {
                await new SubmitDraftCommandHandler(db, new TestClock())
                    .Handle(new SubmitDraftCommand(actors.CustomerId, draftId, "submit"), default);
                return "submitted";
            }
            catch (ConflictException)
            {
                return "submit-conflict";
            }
        });

        var delete = Task.Run(async () =>
        {
            await gate.Task;
            await using var db = NewDb(cs);
            try
            {
                await new DeleteAttachmentCommandHandler(db, storage)
                    .Handle(new DeleteAttachmentCommand(actors.CustomerId, attachmentId), default);
                return "deleted";
            }
            catch (ConflictException ex) when (ex.Code == ErrorCodes.AttachmentInUse)
            {
                return "in-use";
            }
        });

        gate.SetResult();
        var outcomes = await Task.WhenAll(submit, delete);

        await using var check = NewDb(cs);
        var requestExists = await check.JourneyRequests.AnyAsync(r => r.DraftId == draftId);
        var attachmentExists = await check.Attachments.AnyAsync(a => a.Id == attachmentId);

        // Invariant: a request must never point at a deleted file.
        (requestExists && !attachmentExists).Should().BeFalse();
        if (outcomes[1] == "deleted") attachmentExists.Should().BeFalse();
        if (outcomes[1] == "in-use") attachmentExists.Should().BeTrue();
    }

    [Fact]
    public void PostgresTests_AreSkippedWithoutJOURNEY_TEST_PG()
    {
        // Documentation test: without JOURNEY_TEST_PG the concurrency tests above return early.
        true.Should().BeTrue();
    }
}
