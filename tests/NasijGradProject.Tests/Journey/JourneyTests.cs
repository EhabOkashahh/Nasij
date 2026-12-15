using System.Text.Json.Nodes;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.API.Controllers;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
using NasijGradProject.Application.Features.Journey.DesignerRequests;
using NasijGradProject.Application.Features.Journey.Discovery;
using NasijGradProject.Application.Features.Journey.Drafts;
using NasijGradProject.Application.Features.Journey.Measurements;
using NasijGradProject.Application.Features.Journey.Media;
using NasijGradProject.Application.Features.Journey.Requests;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Tests.Journey;

public class JourneyTests
{
    // ---------- status machine ----------

    [Theory]
    [InlineData(RequestStatus.Submitted, RequestActorRole.Designer, RequestStatus.InReview, true)]
    [InlineData(RequestStatus.InReview, RequestActorRole.Designer, RequestStatus.NeedsClarification, true)]
    [InlineData(RequestStatus.InReview, RequestActorRole.Designer, RequestStatus.Accepted, true)]
    [InlineData(RequestStatus.InReview, RequestActorRole.Designer, RequestStatus.Declined, true)]
    [InlineData(RequestStatus.NeedsClarification, RequestActorRole.Designer, RequestStatus.InReview, true)]
    [InlineData(RequestStatus.Submitted, RequestActorRole.Customer, RequestStatus.Cancelled, true)]
    [InlineData(RequestStatus.InReview, RequestActorRole.Customer, RequestStatus.Cancelled, true)]
    [InlineData(RequestStatus.NeedsClarification, RequestActorRole.Customer, RequestStatus.Cancelled, true)]
    [InlineData(RequestStatus.Submitted, RequestActorRole.Designer, RequestStatus.Accepted, false)]
    [InlineData(RequestStatus.Submitted, RequestActorRole.Designer, RequestStatus.Cancelled, false)]
    [InlineData(RequestStatus.InReview, RequestActorRole.Designer, RequestStatus.Cancelled, false)]
    [InlineData(RequestStatus.Accepted, RequestActorRole.Customer, RequestStatus.Cancelled, false)]
    [InlineData(RequestStatus.Declined, RequestActorRole.Customer, RequestStatus.Cancelled, false)]
    [InlineData(RequestStatus.Cancelled, RequestActorRole.Designer, RequestStatus.InReview, false)]
    [InlineData(RequestStatus.NeedsClarification, RequestActorRole.Designer, RequestStatus.Accepted, false)]
    public void TransitionTable_MatchesSpec(
        RequestStatus from, RequestActorRole actor, RequestStatus to, bool allowed)
    {
        JourneyTransitions.IsAllowed(from, actor, to).Should().Be(allowed);
    }

    // ---------- draft replace + concurrency header ----------

    [Fact]
    public async Task Replace_ExampleBody_ReturnsNewVersionAndStoresBrief()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        var result = await world.ReplaceAsync(draftId, world.ExampleBody());

        result.Version.Should().Be(2);
        result.CurrentStep.Should().Be("confirm");
        result.Brief!.Value.GetProperty("garment").GetString().Should().Be("blazer");

        var stored = await world.Db.DesignDrafts.SingleAsync();
        stored.CurrentStep.Should().Be("confirm");
        stored.BriefJson.Should().Contain("\"garment\":\"blazer\"");
        stored.Version.Should().Be(2);
    }

    [Fact]
    public async Task Replace_WithoutIfMatch_Is428_AndStaleIfMatch_Is412()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, world.ExampleBody(), ifMatch: null))
            .Should().ThrowAsync<PreconditionRequiredException>()
            .Where(e => e.Code == ErrorCodes.PreconditionRequired);

        await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, world.ExampleBody(), ifMatch: "\"7\""))
            .Should().ThrowAsync<PreconditionFailedException>()
            .Where(e => e.Code == ErrorCodes.PreconditionFailed);

        (await world.Db.DesignDrafts.SingleAsync()).Version.Should().Be(1);
    }

    [Fact]
    public async Task Replace_OtherCustomerDraft_Is404()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, world.ExampleBody(), customerId: world.OtherCustomerId))
            .Should().ThrowAsync<NotFoundException>()
            .Where(e => e.Code == ErrorCodes.DraftNotFound);
    }

    [Fact]
    public async Task Replace_SameKeySameInput_ReplaysBeforeVersionCheck_DifferentInputIs409()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        var first = await world.ReplaceAsync(draftId, world.ExampleBody(), ifMatch: "\"1\"", key: "k1");
        first.Version.Should().Be(2);

        // The draft is now version 2, but the stale If-Match plus the same key still replays the stored 200.
        var replay = await world.ReplaceAsync(draftId, world.ExampleBody(), ifMatch: "\"1\"", key: "k1");
        replay.DraftId.Should().Be(first.DraftId);
        replay.Version.Should().Be(first.Version);
        replay.CurrentStep.Should().Be(first.CurrentStep);
        replay.Brief!.Value.GetRawText().Should().Be(first.Brief!.Value.GetRawText());

        var different = world.ExampleBody();
        world.BriefOf(different)["notes"] = "Different text";
        await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, different, ifMatch: "\"1\"", key: "k1"))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.IdempotencyKeyReused);
    }

    [Fact]
    public async Task Replace_OmittedChoicesBecomeUnset_AndUnknownFieldsAreRejected()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        await world.ReplaceAsync(draftId, world.ExampleBody());

        var minimal = new JsonObject
        {
            ["brief"] = new JsonObject
            {
                ["designerId"] = world.DesignerId.ToString(),
                ["garment"] = "blazer"
            }
        };
        var result = await world.ReplaceAsync(draftId, minimal, ifMatch: "\"2\"");
        result.Brief!.Value.TryGetProperty("color", out _).Should().BeFalse();
        result.CurrentStep.Should().BeNull();

        var unknown = world.ExampleBody();
        world.BriefOf(unknown)["assetPath"] = "/assets/blazer.png";
        await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, unknown, ifMatch: "\"3\""))
            .Should().ThrowAsync<ValidationException>();
    }

    [Theory]
    [InlineData("style", "not-a-style", "brief.style")]
    [InlineData("style", "/assets/classic.png", "brief.style")]
    public async Task Replace_AssetPathOrUnknownCatalogKey_IsRejected(string field, string value, string expectedField)
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        var body = world.ExampleBody();
        world.BriefOf(body)[field] = value;

        var ex = await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, body))
            .Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Select(e => e.PropertyName).Should().Contain(expectedField);
    }

    [Fact]
    public async Task Replace_SelectedChoiceWithoutValue_AndDelegatedWithValue_AreRejected()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        var emptySelected = world.ExampleBody();
        world.BriefOf(emptySelected)["color"] = new JsonObject { ["state"] = "selected" };
        var ex1 = await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, emptySelected))
            .Should().ThrowAsync<ValidationException>();
        ex1.Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.color");

        var delegatedWithValue = world.ExampleBody();
        world.BriefOf(delegatedWithValue)["fit"] = new JsonObject { ["state"] = "delegated", ["key"] = "slim" };
        var ex2 = await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, delegatedWithValue))
            .Should().ThrowAsync<ValidationException>();
        ex2.Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.fit");

        var delegated = world.ExampleBody();
        world.BriefOf(delegated)["fit"] = new JsonObject { ["state"] = "delegated" };
        (await world.ReplaceAsync(draftId, delegated)).Version.Should().Be(2);
    }

    [Fact]
    public async Task Replace_CatalogKeyNotAvailableForDesigner_IsRejected()
    {
        var world = await JourneyWorld.CreateAsync();
        var shirtAvailability = await world.Db.DesignerAvailabilities
            .SingleAsync(a => a.DesignerId == world.DesignerId && a.Garment == "shirt");
        shirtAvailability.IsAvailable = false;
        await world.Db.SaveChangesAsync();

        var draftId = await world.CreateDraftAsync();
        var body = world.ExampleBody();
        world.BriefOf(body)["garment"] = "shirt";

        await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, body))
            .Should().ThrowAsync<BadRequestException>()
            .Where(e => e.Code == ErrorCodes.DesignOptionUnavailable);
    }

    [Fact]
    public async Task Replace_DeadlineAndBudgetRules()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        var specificWithoutDate = world.ExampleBody();
        world.BriefOf(specificWithoutDate)["deadlinePreference"] = "specificDate";
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, specificWithoutDate))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.deadlineDate");

        var flexibleWithDate = world.ExampleBody();
        world.BriefOf(flexibleWithDate)["deadlineDate"] = "2027-01-10";
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, flexibleWithDate))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.deadlineDate");

        var specific = world.ExampleBody();
        world.BriefOf(specific)["deadlinePreference"] = "specificDate";
        world.BriefOf(specific)["deadlineDate"] = "2027-01-10";
        (await world.ReplaceAsync(draftId, specific)).Version.Should().Be(2);

        var openWithPiasters = world.ExampleBody();
        world.BriefOf(openWithPiasters)["budget"] = new JsonObject { ["state"] = "open", ["piasters"] = 100 };
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, openWithPiasters, ifMatch: "\"2\""))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.budget.piasters");

        var openQuote = world.ExampleBody();
        world.BriefOf(openQuote)["budget"] = new JsonObject { ["state"] = "open" };
        (await world.ReplaceAsync(draftId, openQuote, ifMatch: "\"2\"")).Version.Should().Be(3);
    }

    [Fact]
    public async Task Replace_SizingRules()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        var badSize = world.ExampleBody();
        world.BriefOf(badSize)["sizing"] = new JsonObject { ["method"] = "globalSize", ["globalSize"] = "XXXL" };
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, badSize))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.sizing.globalSize");

        var guidedNoUnit = world.ExampleBody();
        world.BriefOf(guidedNoUnit)["sizing"] = new JsonObject
        {
            ["method"] = "guided", ["chest"] = 98, ["waist"] = 82, ["shoulder"] = 46, ["arm"] = 62
        };
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, guidedNoUnit))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.sizing.unit");

        var outOfRange = world.ExampleBody();
        world.BriefOf(outOfRange)["sizing"] = new JsonObject
        {
            ["method"] = "guided", ["unit"] = "cm", ["chest"] = 900, ["waist"] = 82, ["shoulder"] = 46, ["arm"] = 62
        };
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, outOfRange))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.sizing.chest");

        var guided = world.ExampleBody();
        world.BriefOf(guided)["sizing"] = new JsonObject
        {
            ["method"] = "guided", ["unit"] = "cm", ["chest"] = 98, ["waist"] = 82, ["shoulder"] = 46, ["arm"] = 62
        };
        (await world.ReplaceAsync(draftId, guided)).Version.Should().Be(2);

        var shirt = world.ExampleBody();
        world.BriefOf(shirt)["garment"] = "shirt";
        world.BriefOf(shirt)["sizing"] = new JsonObject { ["method"] = "guided", ["unit"] = "cm", ["chest"] = 98 };
        await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, shirt, ifMatch: "\"2\""))
            .Should().ThrowAsync<BadRequestException>()
            .Where(e => e.Code == ErrorCodes.ShirtSizingRequiresApproval);
    }

    // ---------- drafts lifecycle ----------

    [Fact]
    public async Task Delete_UnsubmittedDraft_Is204_SubmittedDraftIs409()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        await new DeleteDraftCommandHandler(world.Db).Handle(new DeleteDraftCommand(world.CustomerId, draftId), default);
        (await world.Db.DesignDrafts.CountAsync()).Should().Be(0);

        var (submittedDraftId, _) = await world.CreateSubmittedAsync();
        await FluentActions.Awaiting(() => new DeleteDraftCommandHandler(world.Db)
                .Handle(new DeleteDraftCommand(world.CustomerId, submittedDraftId), default))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.DraftSubmitted);
    }

    [Fact]
    public async Task ListDrafts_ShowsOnlyOwnResumableDrafts()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        await world.CreateSubmittedAsync();
        await world.CreateDraftAsync(world.OtherCustomerId);

        var page = await new ListDraftsQueryHandler(world.Db)
            .Handle(new ListDraftsQuery(world.CustomerId, 1, 20), default);

        page.TotalCount.Should().Be(1);
        page.Data.Single().DraftId.Should().Be(draftId);
    }

    // ---------- submission ----------

    [Fact]
    public async Task Submit_CreatesRequestEventAndMarksDraft_RequestIdRecoverable()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        await world.ReplaceAsync(draftId, world.ExampleBody());

        var result = await world.SubmitAsync(draftId, "key-1");

        result.Status.Should().Be("submitted");
        var request = await world.Db.JourneyRequests.SingleAsync();
        request.DraftId.Should().Be(draftId);
        request.DesignerId.Should().Be(world.DesignerId);
        request.CustomerId.Should().Be(world.CustomerId);
        request.Status.Should().Be(RequestStatus.Submitted);
        request.BudgetPiasters.Should().Be(150000);
        request.BriefSnapshotJson.Should().Contain("\"garment\":\"blazer\"");

        var ev = await world.Db.JourneyRequestEvents.SingleAsync();
        ev.ActorRole.Should().Be(RequestActorRole.Customer);
        ev.ActorId.Should().Be(world.CustomerId);
        ev.FromStatus.Should().Be(RequestStatus.Submitted);
        ev.ToStatus.Should().Be(RequestStatus.Submitted);

        var draft = await new GetDraftQueryHandler(world.Db)
            .Handle(new GetDraftQuery(world.CustomerId, draftId), default);
        draft.Status.Should().Be("submitted");
        draft.RequestId.Should().Be(result.RequestId);
    }

    [Fact]
    public async Task Submit_ReplaySameKey_ReturnsSameRequest_DifferentKeyIs409()
    {
        var world = await JourneyWorld.CreateAsync();
        var (draftId, requestId) = await world.CreateSubmittedAsync(key: "key-1");

        var replay = await world.SubmitAsync(draftId, "key-1");
        replay.RequestId.Should().Be(requestId);
        (await world.Db.JourneyRequests.CountAsync()).Should().Be(1);

        await FluentActions.Awaiting(() => world.SubmitAsync(draftId, "key-2"))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.DraftAlreadySubmitted);
    }

    [Fact]
    public async Task Submit_WithoutIdempotencyKey_Is400()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        await world.ReplaceAsync(draftId, world.ExampleBody());

        await FluentActions.Awaiting(() => world.SubmitAsync(draftId, key: null))
            .Should().ThrowAsync<BadRequestException>()
            .Where(e => e.Code == ErrorCodes.IdempotencyKeyRequired);
    }

    [Fact]
    public async Task Submit_MissingStartingMethodOrGarment_IsRejected()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        var body = world.ExampleBody();
        world.BriefOf(body).Remove("startingMethod");
        await world.ReplaceAsync(draftId, body);

        (await FluentActions.Awaiting(() => world.SubmitAsync(draftId, "k"))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.startingMethod");
    }

    [Fact]
    public async Task Submit_PhotoReference_NeedsReadyOwnedImage()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        var body = world.ExampleBody();
        world.BriefOf(body)["startingMethod"] = "photoReference";
        await world.ReplaceAsync(draftId, body);

        (await FluentActions.Awaiting(() => world.SubmitAsync(draftId, "k1"))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.photoReferenceImageId");

        // Another customer's attachment is not accepted.
        var otherAttachment = world.SeedAttachment(world.OtherCustomerId, AttachmentPurpose.PhotoReference);
        var bodyWithOther = world.ExampleBody();
        world.BriefOf(bodyWithOther)["startingMethod"] = "photoReference";
        world.BriefOf(bodyWithOther)["photoReferenceImageId"] = otherAttachment.Id.ToString();
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, bodyWithOther, ifMatch: "\"2\""))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.photoReferenceImageId");

        var ownAttachment = world.SeedAttachment(world.CustomerId, AttachmentPurpose.PhotoReference);
        var bodyWithOwn = world.ExampleBody();
        world.BriefOf(bodyWithOwn)["startingMethod"] = "photoReference";
        world.BriefOf(bodyWithOwn)["photoReferenceImageId"] = ownAttachment.Id.ToString();
        (await world.ReplaceAsync(draftId, bodyWithOwn, ifMatch: "\"2\"")).Version.Should().Be(3);
        (await world.SubmitAsync(draftId, "k2")).Status.Should().Be("submitted");
    }

    [Fact]
    public async Task Submit_OtherStartingMethods_NeedTheirContent()
    {
        var world = await JourneyWorld.CreateAsync();

        var draftId = await world.CreateDraftAsync();
        var occasion = world.ExampleBody();
        world.BriefOf(occasion)["startingMethod"] = "occasionDiscovery";
        await world.ReplaceAsync(draftId, occasion);
        (await FluentActions.Awaiting(() => world.SubmitAsync(draftId, "k1"))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.occasion");

        var written = world.ExampleBody();
        world.BriefOf(written)["startingMethod"] = "writtenIdea";
        world.BriefOf(written)["writtenIdea"] = "   ";
        var draft2 = await world.CreateDraftAsync();
        await world.ReplaceAsync(draft2, written);
        (await FluentActions.Awaiting(() => world.SubmitAsync(draft2, "k2"))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.writtenIdea");

        var voice = world.ExampleBody();
        world.BriefOf(voice)["startingMethod"] = "voiceIdea";
        var draft3 = await world.CreateDraftAsync();
        await world.ReplaceAsync(draft3, voice);
        (await FluentActions.Awaiting(() => world.SubmitAsync(draft3, "k3"))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.voiceRecordingId");
    }

    [Fact]
    public async Task Submit_GuidedSizing_SnapshotsProfile_AndLaterDeleteNeverChangesIt()
    {
        var world = await JourneyWorld.CreateAsync();
        await new SaveMeasurementsCommandHandler(world.Db, world.Clock).Handle(
            new SaveMeasurementsCommand(world.CustomerId, new MeasurementProfileRequest(
                "guided", "cm", "blazer", 98, 82, 46, 62, null, 175)), default);

        var draftId = await world.CreateDraftAsync();
        var body = world.ExampleBody();
        world.BriefOf(body)["sizing"] = new JsonObject
        {
            ["method"] = "guided", ["unit"] = "cm", ["chest"] = 98, ["waist"] = 82, ["shoulder"] = 46, ["arm"] = 62
        };
        await world.ReplaceAsync(draftId, body);
        await world.SubmitAsync(draftId, "k1");

        await new DeleteMeasurementsCommandHandler(world.Db).Handle(
            new DeleteMeasurementsCommand(world.CustomerId), default);

        var detail = await new GetRequestQueryHandler(world.Db)
            .Handle(new GetRequestQuery(world.CustomerId, (await world.Db.JourneyRequests.SingleAsync()).Id), default);
        detail.MeasurementSnapshot!.Value.GetProperty("chest").GetDecimal().Should().Be(98);
        detail.MeasurementSnapshot!.Value.GetProperty("unit").GetString().Should().Be("cm");
    }

    [Fact]
    public async Task Submit_GuidedSizing_WithoutSavedProfile_IsRejected()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();
        var body = world.ExampleBody();
        world.BriefOf(body)["sizing"] = new JsonObject
        {
            ["method"] = "guided", ["unit"] = "cm", ["chest"] = 98, ["waist"] = 82, ["shoulder"] = 46, ["arm"] = 62
        };
        await world.ReplaceAsync(draftId, body);

        (await FluentActions.Awaiting(() => world.SubmitAsync(draftId, "k"))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.sizing.method");
    }

    [Fact]
    public async Task Submit_DeferredSizing_KeepsValuesPrivate()
    {
        var world = await JourneyWorld.CreateAsync();
        await new SaveMeasurementsCommandHandler(world.Db, world.Clock).Handle(
            new SaveMeasurementsCommand(world.CustomerId, new MeasurementProfileRequest(
                "deferred", "cm", "blazer", 98, null, null, null, null, null)), default);

        var draftId = await world.CreateDraftAsync();
        var body = world.ExampleBody();
        world.BriefOf(body)["sizing"] = new JsonObject { ["method"] = "deferred" };
        await world.ReplaceAsync(draftId, body);
        var submitted = await world.SubmitAsync(draftId, "k");

        var detail = await new DesignerRequestDetailResponseMapping().Map(world, submitted.RequestId);
        detail.MeasurementSnapshot.Should().NotBeNull();
        detail.MeasurementSnapshot!.Value.GetProperty("method").GetString().Should().Be("deferred");
        detail.MeasurementSnapshot!.Value.TryGetProperty("chest", out _).Should().BeFalse();
        detail.MeasurementSnapshot!.Value.ToString().Should().NotContain("98");
    }

    // ---------- attachments ----------

    [Fact]
    public async Task Upload_DetectsRealContentType_AndRejectsMismatchedPurpose()
    {
        var world = await JourneyWorld.CreateAsync();
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0 };
        var upload = new UploadAttachmentCommandHandler(world.Db, world.Storage, world.Signer, world.Options, world.Clock);

        var result = await upload.Handle(
            new UploadAttachmentCommand(world.CustomerId, new MemoryStream(png), "photo.exe", "inspiration", false), default);
        result.ContentType.Should().Be("image/png");
        result.Status.Should().Be("ready");
        result.Url.Should().Contain("/api/v1/attachments/");

        await FluentActions.Awaiting(() => upload.Handle(
                new UploadAttachmentCommand(world.CustomerId, new MemoryStream(png), "note.ogg", "voiceNote", true), default))
            .Should().ThrowAsync<BadRequestException>()
            .Where(e => e.Code == ErrorCodes.AttachmentTypeNotAllowed);

        var text = System.Text.Encoding.UTF8.GetBytes("hello world");
        await FluentActions.Awaiting(() => upload.Handle(
                new UploadAttachmentCommand(world.CustomerId, new MemoryStream(text), "fake.png", "inspiration", false), default))
            .Should().ThrowAsync<BadRequestException>()
            .Where(e => e.Code == ErrorCodes.AttachmentTypeNotAllowed);
    }

    [Fact]
    public async Task Upload_WithoutStorage_Is503_AndOversizeIs413()
    {
        var world = await JourneyWorld.CreateAsync();
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0 };

        world.Storage.IsConfigured = false;
        var upload = new UploadAttachmentCommandHandler(world.Db, world.Storage, world.Signer, world.Options, world.Clock);
        await FluentActions.Awaiting(() => upload.Handle(
                new UploadAttachmentCommand(world.CustomerId, new MemoryStream(png), "a.png", "inspiration", false), default))
            .Should().ThrowAsync<ServiceUnavailableException>()
            .Where(e => e.Code == ErrorCodes.StorageNotConfigured);

        world.Storage.IsConfigured = true;
        world.Options.MaxImageBytes = 4;
        await FluentActions.Awaiting(() => upload.Handle(
                new UploadAttachmentCommand(world.CustomerId, new MemoryStream(png), "a.png", "inspiration", false), default))
            .Should().ThrowAsync<PayloadTooLargeException>()
            .Where(e => e.Code == ErrorCodes.AttachmentTooLarge);
    }

    [Fact]
    public async Task Delete_AttachmentInDraftOrRequest_Is409_UnusedIsDeleted()
    {
        var world = await JourneyWorld.CreateAsync();
        var photo = world.SeedAttachment(world.CustomerId, AttachmentPurpose.PhotoReference);
        var unused = world.SeedAttachment(world.CustomerId, AttachmentPurpose.Inspiration);

        var body = world.ExampleBody();
        world.BriefOf(body)["startingMethod"] = "photoReference";
        world.BriefOf(body)["photoReferenceImageId"] = photo.Id.ToString();
        var draftId = await world.CreateDraftAsync();
        await world.ReplaceAsync(draftId, body);

        var delete = new DeleteAttachmentCommandHandler(world.Db, world.Storage);
        await FluentActions.Awaiting(() => delete.Handle(
                new DeleteAttachmentCommand(world.CustomerId, photo.Id), default))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.AttachmentInUse);

        await world.SubmitAsync(draftId, "k");
        await FluentActions.Awaiting(() => delete.Handle(
                new DeleteAttachmentCommand(world.CustomerId, photo.Id), default))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.AttachmentInUse);

        await delete.Handle(new DeleteAttachmentCommand(world.CustomerId, unused.Id), default);
        (await world.Db.Attachments.AnyAsync(a => a.Id == unused.Id)).Should().BeFalse();

        // Another customer cannot touch it (404, same as missing).
        await FluentActions.Awaiting(() => delete.Handle(
                new DeleteAttachmentCommand(world.OtherCustomerId, photo.Id), default))
            .Should().ThrowAsync<NotFoundException>()
            .Where(e => e.Code == ErrorCodes.AttachmentNotFound);
    }

    [Fact]
    public async Task Inspirations_ListOnlyOwnReadyInspirationImages()
    {
        var world = await JourneyWorld.CreateAsync();
        world.SeedAttachment(world.CustomerId, AttachmentPurpose.Inspiration);
        world.SeedAttachment(world.CustomerId, AttachmentPurpose.Logo);
        world.SeedAttachment(world.CustomerId, AttachmentPurpose.Inspiration, AttachmentStatus.Ready);
        world.SeedAttachment(world.OtherCustomerId, AttachmentPurpose.Inspiration);

        var page = await new GetMyInspirationsQueryHandler(world.Db, world.Signer)
            .Handle(new GetMyInspirationsQuery(world.CustomerId, 1, 20), default);
        page.TotalCount.Should().Be(2);
    }

    // ---------- measurements ----------

    [Fact]
    public async Task Measurements_SaveReadDelete_AndRules()
    {
        var world = await JourneyWorld.CreateAsync();
        var save = new SaveMeasurementsCommandHandler(world.Db, world.Clock);

        (await FluentActions.Awaiting(() => save.Handle(new SaveMeasurementsCommand(world.CustomerId,
                    new MeasurementProfileRequest("guided", "cm", "blazer", 98, 82, 46, null, null, null)), default))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("arm");

        await FluentActions.Awaiting(() => save.Handle(new SaveMeasurementsCommand(world.CustomerId,
                new MeasurementProfileRequest("guided", "cm", "shirt", 98, 82, 46, 62, null, null)), default))
            .Should().ThrowAsync<BadRequestException>()
            .Where(e => e.Code == ErrorCodes.ShirtSizingRequiresApproval);

        var deferred = await save.Handle(new SaveMeasurementsCommand(world.CustomerId,
            new MeasurementProfileRequest("deferred", "in", null, 40, null, null, null, null, null)), default);
        deferred.Method.Should().Be("deferred");
        deferred.Chest.Should().Be(40);

        var read = await new GetMeasurementsQueryHandler(world.Db)
            .Handle(new GetMeasurementsQuery(world.CustomerId), default);
        read.Method.Should().Be("deferred");

        await new DeleteMeasurementsCommandHandler(world.Db)
            .Handle(new DeleteMeasurementsCommand(world.CustomerId), default);
        await new DeleteMeasurementsCommandHandler(world.Db)
            .Handle(new DeleteMeasurementsCommand(world.CustomerId), default);

        await FluentActions.Awaiting(() => new GetMeasurementsQueryHandler(world.Db)
                .Handle(new GetMeasurementsQuery(world.CustomerId), default))
            .Should().ThrowAsync<NotFoundException>()
            .Where(e => e.Code == ErrorCodes.MeasurementProfileNotFound);
    }

    // ---------- tracking + designer ----------

    [Fact]
    public async Task RequestDetailAndEvents_AreOwnerScoped()
    {
        var world = await JourneyWorld.CreateAsync();
        var (_, requestId) = await world.CreateSubmittedAsync();

        var detail = await new GetRequestQueryHandler(world.Db)
            .Handle(new GetRequestQuery(world.CustomerId, requestId), default);
        detail.Status.Should().Be("submitted");

        await FluentActions.Awaiting(() => new GetRequestQueryHandler(world.Db)
                .Handle(new GetRequestQuery(world.OtherCustomerId, requestId), default))
            .Should().ThrowAsync<NotFoundException>()
            .Where(e => e.Code == ErrorCodes.RequestNotFound);

        await FluentActions.Awaiting(() => new GetRequestEventsQueryHandler(world.Db)
                .Handle(new GetRequestEventsQuery(world.OtherCustomerId, requestId), default))
            .Should().ThrowAsync<NotFoundException>()
            .Where(e => e.Code == ErrorCodes.RequestNotFound);

        var events = await new GetRequestEventsQueryHandler(world.Db)
            .Handle(new GetRequestEventsQuery(world.CustomerId, requestId), default);
        events.Should().HaveCount(1);
        events[0].ToStatus.Should().Be("submitted");
    }

    [Fact]
    public async Task CustomerCancel_AllowedBeforeAcceptance_ThenTerminal()
    {
        var world = await JourneyWorld.CreateAsync();
        var (_, requestId) = await world.CreateSubmittedAsync();
        await world.DesignerEventAsync(requestId, "inReview");
        await world.DesignerEventAsync(requestId, "needsClarification");

        var cancel = new CancelRequestCommandHandler(world.Db, world.Clock);
        var detail = await cancel.Handle(new CancelRequestCommand(world.CustomerId, requestId), default);
        detail.Status.Should().Be("cancelled");

        await FluentActions.Awaiting(() => cancel.Handle(new CancelRequestCommand(world.CustomerId, requestId), default))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.InvalidStatusTransition);

        await FluentActions.Awaiting(() => world.DesignerEventAsync(requestId, "inReview"))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.InvalidStatusTransition);

        var events = await world.Db.JourneyRequestEvents.OrderBy(e => e.CreatedAtUtc).ToListAsync();
        events.Last().ActorRole.Should().Be(RequestActorRole.Customer);
        events.Last().ToStatus.Should().Be(RequestStatus.Cancelled);
    }

    [Fact]
    public async Task Designer_SeesOnlyAssignedRequests_AndIllegalTransitionsAre409()
    {
        var world = await JourneyWorld.CreateAsync();
        var (_, requestId) = await world.CreateSubmittedAsync();

        var list = await new ListDesignerRequestsQueryHandler(world.Db)
            .Handle(new ListDesignerRequestsQuery(world.DesignerId, null, 1, 20), default);
        list.TotalCount.Should().Be(1);

        var otherList = await new ListDesignerRequestsQueryHandler(world.Db)
            .Handle(new ListDesignerRequestsQuery(world.OtherDesignerId, null, 1, 20), default);
        otherList.TotalCount.Should().Be(0);

        await FluentActions.Awaiting(() => new GetDesignerRequestQueryHandler(world.Db)
                .Handle(new GetDesignerRequestQuery(world.OtherDesignerId, requestId), default))
            .Should().ThrowAsync<NotFoundException>()
            .Where(e => e.Code == ErrorCodes.RequestNotFound);

        // accepted directly from submitted is not allowed
        await FluentActions.Awaiting(() => world.DesignerEventAsync(requestId, "accepted"))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.InvalidStatusTransition);

        var ev = await world.DesignerEventAsync(requestId, "inReview");
        ev.ActorRole.Should().Be("designer");
        ev.FromStatus.Should().Be("submitted");
        ev.ToStatus.Should().Be("inReview");

        await FluentActions.Awaiting(() => world.DesignerEventAsync(requestId, "anythingElse"))
            .Should().ThrowAsync<ValidationException>();

        // Cancel after acceptance is rejected.
        await world.DesignerEventAsync(requestId, "accepted");
        await FluentActions.Awaiting(() => new CancelRequestCommandHandler(world.Db, world.Clock)
                .Handle(new CancelRequestCommand(world.CustomerId, requestId), default))
            .Should().ThrowAsync<ConflictException>()
            .Where(e => e.Code == ErrorCodes.InvalidStatusTransition);
    }

    // ---------- discovery ----------

    [Fact]
    public async Task Discovery_SearchProfilePortfolioReviewsOptions()
    {
        var world = await JourneyWorld.CreateAsync();
        var design = new Design { DesignerId = world.DesignerId, Title = "Evening coat" };
        world.Db.Designs.Add(design);
        world.Db.PortfolioItems.Add(new PortfolioItem
        {
            DesignerId = world.DesignerId, ItemNumber = "NSJ-001", Title = "Coat", FilePath = "/files/coat.png"
        });
        world.Db.DesignReviews.Add(new DesignReview
        {
            DesignId = design.Id, ReviewType = ReviewType.Technical, Decision = ReviewDecision.Approved,
            Comments = "Looks good"
        });
        await world.Db.SaveChangesAsync();

        var search = await new GetDesignersQueryHandler(world.Db)
            .Handle(new GetDesignersQuery("dina", null, 1, 20), default);
        search.TotalCount.Should().Be(1);
        search.Data.Single().AvailableGarments.Should().Contain(["blazer", "dress", "shirt"]);

        var profile = await new GetDesignerProfileQueryHandler(world.Db)
            .Handle(new GetDesignerProfileQuery(world.DesignerId), default);
        profile.Name.Should().Be("dina");

        var portfolio = await new GetDesignerPortfolioQueryHandler(world.Db)
            .Handle(new GetDesignerPortfolioQuery(world.DesignerId, 1, 20), default);
        portfolio.TotalCount.Should().Be(1);

        var reviews = await new GetDesignerReviewsQueryHandler(world.Db)
            .Handle(new GetDesignerReviewsQuery(world.DesignerId, 1, 20), default);
        reviews.Data.Single().Comments.Should().Be("Looks good");

        var options = await new GetDesignOptionsQueryHandler(world.Db)
            .Handle(new GetDesignOptionsQuery(world.DesignerId, "ar"), default);
        options.Locale.Should().Be("ar");
        options.Colors.Should().Contain(c => c.Key == "olive" && c.Name == "زيتي");
        options.Styles.Keys.Should().Contain(["blazer", "dress", "shirt"]);
        options.Sizes.Should().Equal("xs", "s", "m", "l", "xl", "xxl");
        options.MeasurementRules.Garments["shirt"].ApprovalRequired.Should().BeTrue();
        options.MeasurementRules.Garments["dress"].Required.Should().Contain(["hips", "height"]);

        // Unavailable garment is not offered.
        var availability = await world.Db.DesignerAvailabilities
            .SingleAsync(a => a.DesignerId == world.DesignerId && a.Garment == "dress");
        availability.IsAvailable = false;
        await world.Db.SaveChangesAsync();
        var reduced = await new GetDesignOptionsQueryHandler(world.Db)
            .Handle(new GetDesignOptionsQuery(world.DesignerId, null), default);
        reduced.Garments.Select(g => g.Key).Should().NotContain("dress");
        reduced.Styles.Keys.Should().NotContain("dress");
    }

    // ---------- route authorization metadata ----------

    [Theory]
    [InlineData(typeof(DesignersController), null)]
    [InlineData(typeof(MeController), "CustomerOnly")]
    [InlineData(typeof(AttachmentsController), "CustomerOnly")]
    [InlineData(typeof(DesignDraftsController), "CustomerOnly")]
    [InlineData(typeof(DesignRequestsController), "CustomerOnly")]
    [InlineData(typeof(DesignerRequestsController), "DesignerOnly")]
    public void Controllers_RequireTheDocumentedPolicy(Type controller, string? policy)
    {
        var authorize = controller.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .ToList();

        authorize.Should().NotBeEmpty(because: "every journey route requires a token");
        authorize.Should().Contain(a => a.Policy == policy);
    }
}

/// <summary>Small helper to read the designer detail view from a stored request.</summary>
internal sealed class DesignerRequestDetailResponseMapping
{
    public async Task<DesignerRequestDetailResponse> Map(JourneyWorld world, Guid requestId) =>
        await new GetDesignerRequestQueryHandler(world.Db)
            .Handle(new GetDesignerRequestQuery(world.DesignerId, requestId), default);
}
