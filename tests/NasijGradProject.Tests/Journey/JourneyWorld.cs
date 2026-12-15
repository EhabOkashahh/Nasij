using System.Text.Json.Nodes;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.DesignerRequests;
using NasijGradProject.Application.Features.Journey.Drafts;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Tests.Journey;

internal sealed class FixedClock : IDateTime
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);
}

internal sealed class InMemoryAttachmentStorage : IAttachmentStorage
{
    public bool IsConfigured { get; set; } = true;
    public Dictionary<string, byte[]> Files { get; } = [];

    public Task WriteAsync(string key, Stream content, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        content.CopyTo(copy);
        Files[key] = copy.ToArray();
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct) =>
        Task.FromResult<Stream?>(Files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null);

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        Files.Remove(key);
        return Task.CompletedTask;
    }
}

internal sealed class TestAttachmentUrlSigner : IAttachmentUrlSigner
{
    public string CreateUrl(Guid attachmentId, out DateTime expiresAtUtc)
    {
        expiresAtUtc = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        return $"/api/v1/attachments/{attachmentId}/content?exp=1&sig=valid";
    }

    public bool Verify(Guid attachmentId, long expUnixSeconds, string? signature) => signature == "valid";
}

/// <summary>In-memory world for the journey handlers: seeded catalog, designer, customers and fake services.</summary>
internal sealed class JourneyWorld
{
    public WriteDbContext Db { get; }
    public FixedClock Clock { get; } = new();
    public InMemoryAttachmentStorage Storage { get; } = new();
    public TestAttachmentUrlSigner Signer { get; } = new();
    public AttachmentStorageOptions Options { get; } = new();

    public Guid CustomerId { get; } = Guid.NewGuid();
    public Guid OtherCustomerId { get; } = Guid.NewGuid();
    public Guid DesignerId { get; } = Guid.NewGuid();
    public Guid OtherDesignerId { get; } = Guid.NewGuid();

    private JourneyWorld(WriteDbContext db) => Db = db;

    public static async Task<JourneyWorld> CreateAsync()
    {
        var world = new JourneyWorld(TestDb.CreateWriteDb());
        world.Db.DesignCatalogOptions.AddRange(DesignCatalogSeed.Options);
        world.Db.Users.Add(NewCustomer(world.CustomerId, "sara"));
        world.Db.Users.Add(NewCustomer(world.OtherCustomerId, "mona"));
        world.Db.Users.Add(NewDesigner(world.DesignerId, "dina"));
        world.Db.Users.Add(NewDesigner(world.OtherDesignerId, "huda"));
        foreach (var designerId in new[] { world.DesignerId, world.OtherDesignerId })
        {
            foreach (var garment in JourneyCatalog.Garments)
            {
                world.Db.DesignerAvailabilities.Add(new DesignerAvailability
                {
                    DesignerId = designerId,
                    Garment = garment,
                    IsAvailable = true
                });
            }
        }

        await world.Db.SaveChangesAsync();
        return world;
    }

    private static Customer NewCustomer(Guid id, string name) => new()
    {
        Id = id,
        Name = name,
        Email = $"{name}@test.local",
        NormalizedEmail = $"{name}@TEST.LOCAL".ToUpperInvariant(),
        PasswordHash = "hash",
        Role = Role.Customer,
        AccountStatus = AccountStatus.Active,
        CustomerType = CustomerType.Individual
    };

    private static Designer NewDesigner(Guid id, string name) => new()
    {
        Id = id,
        Name = name,
        Email = $"{name}@test.local",
        NormalizedEmail = $"{name}@TEST.LOCAL".ToUpperInvariant(),
        PasswordHash = "hash",
        Role = Role.Designer,
        AccountStatus = AccountStatus.Active,
        Specialization = "Tailoring"
    };

    public JsonObject ExampleBody() => new()
    {
        ["currentStep"] = "confirm",
        ["brief"] = new JsonObject
        {
            ["designerId"] = DesignerId.ToString(),
            ["startingMethod"] = "directPiece",
            ["garment"] = "blazer",
            ["style"] = "classic",
            ["color"] = new JsonObject { ["state"] = "selected", ["key"] = "olive" },
            ["fit"] = new JsonObject { ["state"] = "selected", ["key"] = "regular" },
            ["specificMaterial"] = new JsonObject { ["state"] = "selected", ["key"] = "linen" },
            ["details"] = new JsonObject
            {
                ["pocket"] = new JsonObject { ["state"] = "selected", ["key"] = "flap" }
            },
            ["extras"] = new JsonObject
            {
                ["initials"] = new JsonObject { ["state"] = "selected", ["text"] = "MH", ["placement"] = "left" }
            },
            ["sizing"] = new JsonObject { ["method"] = "globalSize", ["globalSize"] = "m" },
            ["deadlinePreference"] = "flexible",
            ["budget"] = new JsonObject { ["state"] = "amount", ["piasters"] = 150000 },
            ["notes"] = "Room for layering"
        }
    };

    public JsonObject BriefOf(JsonObject body) => (JsonObject)body["brief"]!;

    public async Task<Guid> CreateDraftAsync(Guid? customerId = null)
    {
        var result = await new CreateDraftCommandHandler(Db, Clock).Handle(
            new CreateDraftCommand(customerId ?? CustomerId, "designer"), CancellationToken.None);
        return result.DraftId;
    }

    public Task<DraftResponse> ReplaceAsync(
        Guid draftId, JsonObject body, string? ifMatch = "\"1\"", string? key = null, Guid? customerId = null) =>
        new ReplaceDraftCommandHandler(Db, Clock).Handle(
            new ReplaceDraftCommand(customerId ?? CustomerId, draftId, ifMatch, key, body), CancellationToken.None);

    public Task<SubmitResponse> SubmitAsync(Guid draftId, string? key = "submit-key", Guid? customerId = null) =>
        new SubmitDraftCommandHandler(Db, Clock).Handle(
            new SubmitDraftCommand(customerId ?? CustomerId, draftId, key), CancellationToken.None);

    public Task<RequestEventResponse> DesignerEventAsync(Guid requestId, string transition, Guid? designerId = null) =>
        new RecordDesignerEventCommandHandler(Db, Clock).Handle(
            new RecordDesignerEventCommand(designerId ?? DesignerId, requestId,
                new DesignerTransitionRequest(transition, null)), CancellationToken.None);

    public Attachment SeedAttachment(Guid customerId, AttachmentPurpose purpose, AttachmentStatus status = AttachmentStatus.Ready)
    {
        var attachment = new Attachment
        {
            CustomerId = customerId,
            Purpose = purpose,
            Status = status,
            ContentType = purpose == AttachmentPurpose.VoiceNote ? "audio/ogg" : "image/png",
            SizeBytes = 16,
            StorageKey = $"{customerId:N}/{Guid.NewGuid():N}.bin",
            CreatedAtUtc = Clock.UtcNow
        };
        Db.Attachments.Add(attachment);
        Db.SaveChanges();
        return attachment;
    }

    public async Task<(Guid DraftId, Guid RequestId)> CreateSubmittedAsync(JsonObject? body = null, string key = "submit-key")
    {
        var draftId = await CreateDraftAsync();
        await ReplaceAsync(draftId, body ?? ExampleBody());
        var submitted = await SubmitAsync(draftId, key);
        return (draftId, submitted.RequestId);
    }
}
