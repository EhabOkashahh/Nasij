using System.Text.Json.Nodes;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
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
/// string of a DISPOSABLE local PostgreSQL database (never a hosted one). Without it these tests are SKIPPED.
/// When it is set but the database is unreachable, they fail loudly.
/// </summary>
[Trait("Category", "Database")]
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
        var cs = PostgresGuard.ConnectionString();

        var db = NewDb(cs);
        try
        {
            db.Database.Migrate();
        }
        catch (Exception ex)
        {
            db.Dispose();
            PostgresGuard.FailIfUnreachable(ex);
        }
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

    [PostgresFact]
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

        // Invariant: one request, one event, and every caller gets the same response.
        results.Distinct().Should().HaveCount(1);
        results.Select(r => r.RequestId).Distinct().Should().HaveCount(1);
        await using var check = NewDb(cs);
        (await check.JourneyRequests.CountAsync(r => r.DraftId == draftId)).Should().Be(1);
        (await check.JourneyRequestEvents.CountAsync(e => e.RequestId == results[0].RequestId)).Should().Be(1);
        (await check.IdempotencyRecords.CountAsync()).Should().BeGreaterThan(0);
    }

    [PostgresFact]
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

    [PostgresFact]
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

    [PostgresFact]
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

    [PostgresFact]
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

        // Invariant: events are append-only. The sequence has the submit event, the inReview event and
        // exactly one final event whose target matches the request status.
        var events = await check.JourneyRequestEvents.Where(e => e.RequestId == requestId).ToListAsync();
        events.Should().HaveCount(3);
        events.Count(e => e.FromStatus == RequestStatus.Submitted && e.ToStatus == RequestStatus.Submitted)
            .Should().Be(1);
        events.Count(e => e.FromStatus == RequestStatus.Submitted && e.ToStatus == RequestStatus.InReview)
            .Should().Be(1);
        var finalEvents = events.Where(e => e.FromStatus == RequestStatus.InReview).ToList();
        finalEvents.Should().ContainSingle();
        finalEvents[0].ToStatus.Should().Be(request.Status);
        if (outcomes[0] == "cancel-won")
            finalEvents[0].ActorRole.Should().Be(RequestActorRole.Customer);
        else
            finalEvents[0].ActorRole.Should().Be(RequestActorRole.Designer);
    }

    [PostgresFact]
    public async Task CancelAndAcceptLoadedTogether_StatusConcurrencyTokenRejectsTheStaleSave()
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

        // Both actors load the request in the same state before either writes: the classic lost-update race.
        await using var cancelDb = NewDb(cs);
        await using var acceptDb = NewDb(cs);
        var cancelRequest = await cancelDb.JourneyRequests.SingleAsync(r => r.Id == requestId);
        var acceptRequest = await acceptDb.JourneyRequests.SingleAsync(r => r.Id == requestId);
        cancelRequest.Status.Should().Be(RequestStatus.InReview);
        acceptRequest.Status.Should().Be(RequestStatus.InReview);

        var now = DateTime.UtcNow;
        cancelDb.JourneyRequestEvents.Add(JourneyTransitions.Apply(
            cancelRequest, RequestActorRole.Customer, actors.CustomerId, RequestStatus.Cancelled, null, now));
        await cancelDb.SaveChangesAsync();

        acceptDb.JourneyRequestEvents.Add(JourneyTransitions.Apply(
            acceptRequest, RequestActorRole.Designer, actors.DesignerId, RequestStatus.Accepted, null, now));
        var act = async () => await acceptDb.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();

        await using var check = NewDb(cs);
        var final = await check.JourneyRequests.SingleAsync(r => r.Id == requestId);
        final.Status.Should().Be(RequestStatus.Cancelled);
        (await check.JourneyRequestEvents.CountAsync(e => e.RequestId == requestId)).Should().Be(3);
    }

    [PostgresFact]
    public async Task DatabaseRejectsDeletingAttachmentReferencedByASubmittedRequest()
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
                StorageKey = $"{actors.CustomerId:N}/fk.png"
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

        await using (var submitDb = NewDb(cs))
        {
            await new SubmitDraftCommandHandler(submitDb, new TestClock())
                .Handle(new SubmitDraftCommand(actors.CustomerId, draftId, "submit-fk"), default);
        }

        await using var check = NewDb(cs);
        (await check.AttachmentReferences.AnyAsync(r => r.AttachmentId == attachmentId && r.RequestId != null))
            .Should().BeTrue();

        // The Restrict foreign key is the last guard: even a direct row delete must be rejected by PostgreSQL.
        var act = async () =>
        {
            await using var db = NewDb(cs);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM write.\"Attachments\" WHERE \"Id\" = {attachmentId}");
        };
        var ex = await act.Should().ThrowAsync<PostgresException>();
        ex.Which.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
        (await check.Attachments.AnyAsync(a => a.Id == attachmentId)).Should().BeTrue();
    }

    [PostgresFact]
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
}
