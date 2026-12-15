using System.Text.Json.Nodes;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Journey.Drafts;

internal static class DraftMapping
{
    public static DraftResponse ToResponse(DesignDraft draft, Guid? requestId) => new(
        draft.Id,
        draft.CurrentStep,
        JourneyEnumText.ToApi(draft.Status),
        draft.Version,
        JourneyJson.Element(draft.BriefJson),
        draft.SubmittedAtUtc,
        requestId,
        draft.CreatedAtUtc,
        draft.UpdatedAtUtc ?? draft.CreatedAtUtc);
}

internal static class DraftSteps
{
    public static string? Normalize(string? raw)
    {
        if (raw is null) return null;
        if (!JourneyEnumText.TryParse<JourneyStep>(raw, out var step))
            throw JourneyValidation.Fail("currentStep", "currentStep is not a known journey step.");
        return JourneyEnumText.ToApi(step);
    }

    public static string? ReadNode(JsonNode? node)
    {
        if (node is null) return null;
        if (node is JsonValue value && value.TryGetValue<string>(out var text)) return Normalize(text);
        throw JourneyValidation.Fail("currentStep", "currentStep must be a string.");
    }
}

public sealed record CreateDraftCommand(Guid CustomerId, string? CurrentStep) : IRequest<DraftResponse>;

public sealed class CreateDraftCommandHandler(IApplicationDbContext db, IDateTime clock)
    : IRequestHandler<CreateDraftCommand, DraftResponse>
{
    public async Task<DraftResponse> Handle(CreateDraftCommand command, CancellationToken ct)
    {
        var step = DraftSteps.Normalize(command.CurrentStep);
        var draft = new DesignDraft
        {
            CustomerId = command.CustomerId,
            Status = DraftStatus.Draft,
            CurrentStep = step,
            Version = 1,
            CreatedAtUtc = clock.UtcNow
        };

        db.DesignDrafts.Add(draft);
        await db.SaveChangesAsync(ct);
        return DraftMapping.ToResponse(draft, null);
    }
}

public sealed record ListDraftsQuery(Guid CustomerId, int PageIndex, int PageSize)
    : IRequest<PaginatedResponse<DraftSummaryResponse>>;

public sealed class ListDraftsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListDraftsQuery, PaginatedResponse<DraftSummaryResponse>>
{
    public async Task<PaginatedResponse<DraftSummaryResponse>> Handle(ListDraftsQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = JourneyPaging.Check(request.PageIndex, request.PageSize);

        var query = db.DesignDrafts.Where(d =>
            d.CustomerId == request.CustomerId && d.Status == DraftStatus.Draft);

        var total = await query.CountAsync(ct);
        var data = await query
            .OrderByDescending(d => d.UpdatedAtUtc ?? d.CreatedAtUtc)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DraftSummaryResponse(
                d.Id, d.CurrentStep, JourneyEnumText.ToApi(d.Status), d.Version,
                d.UpdatedAtUtc ?? d.CreatedAtUtc))
            .ToListAsync(ct);

        return new PaginatedResponse<DraftSummaryResponse>(pageIndex, pageSize, total, data);
    }
}

public sealed record GetDraftQuery(Guid CustomerId, Guid DraftId) : IRequest<DraftResponse>;

public sealed class GetDraftQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDraftQuery, DraftResponse>
{
    public async Task<DraftResponse> Handle(GetDraftQuery request, CancellationToken ct)
    {
        var draft = await db.DesignDrafts
            .FirstOrDefaultAsync(d => d.Id == request.DraftId && d.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.DraftNotFound);

        var requestId = await db.JourneyRequests
            .Where(r => r.DraftId == draft.Id)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(ct);

        return DraftMapping.ToResponse(draft, requestId);
    }
}

public sealed record ReplaceDraftCommand(
    Guid CustomerId,
    Guid DraftId,
    string? IfMatch,
    string? IdempotencyKey,
    JsonObject Body) : IRequest<DraftResponse>;

public sealed class ReplaceDraftCommandHandler(IApplicationDbContext db, IDateTime clock)
    : IRequestHandler<ReplaceDraftCommand, DraftResponse>
{
    public async Task<DraftResponse> Handle(ReplaceDraftCommand command, CancellationToken ct)
    {
        var scope = $"PUT:draft:{command.DraftId}";
        var key = string.IsNullOrWhiteSpace(command.IdempotencyKey) ? null : command.IdempotencyKey.Trim();
        var inputHash = JourneyJson.Hash(command.Body.ToJsonString());

        // 1. The stored idempotency result is checked BEFORE version validation.
        if (key is not null)
        {
            var stored = await db.IdempotencyRecords.FirstOrDefaultAsync(
                r => r.CustomerId == command.CustomerId && r.Scope == scope && r.Key == key, ct);

            if (stored is not null)
            {
                if (stored.RequestHash != inputHash)
                    throw new ConflictException(ErrorCodes.IdempotencyKeyReused);
                return JourneyJson.Deserialize<DraftResponse>(stored.ResponseJson);
            }
        }

        // 2. If-Match is required (428 when absent, 412 when stale).
        var expectedVersion = ParseIfMatch(command.IfMatch);

        // 3. Ownership and state.
        var draft = await db.DesignDrafts
            .FirstOrDefaultAsync(d => d.Id == command.DraftId && d.CustomerId == command.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.DraftNotFound);

        if (draft.Status == DraftStatus.Submitted)
            throw new ConflictException(ErrorCodes.DraftSubmitted);

        if (draft.Version != expectedVersion)
            throw new PreconditionFailedException(ErrorCodes.PreconditionFailed);

        // 4. Validate the replacement body.
        foreach (var pair in command.Body)
        {
            if (pair.Key is not ("currentStep" or "brief"))
                throw JourneyValidation.Fail($"body.{pair.Key}", $"'{pair.Key}' is not a known field.");
        }

        string? newStep = null;
        if (command.Body.TryGetPropertyValue("currentStep", out var stepNode))
            newStep = DraftSteps.ReadNode(stepNode);

        JsonObject? brief = null;
        if (command.Body.TryGetPropertyValue("brief", out var briefNode) && briefNode is not null)
        {
            if (briefNode is not JsonObject briefObject)
                throw JourneyValidation.Fail("brief", "brief must be an object.");
            brief = briefObject;
        }

        var validator = new BriefValidator(db, command.CustomerId);
        await validator.ValidateAsync(brief, forSubmit: false, ct);

        // 5. Replace the whole draft.
        draft.CurrentStep = newStep;
        draft.BriefJson = brief?.ToJsonString();
        draft.Version = expectedVersion + 1;
        draft.UpdatedAtUtc = clock.UtcNow;

        var existingReferences = await db.AttachmentReferences
            .Where(r => r.DraftId == draft.Id)
            .ToListAsync(ct);
        db.AttachmentReferences.RemoveRange(existingReferences);

        foreach (var attachmentId in validator.ReferencedAttachmentIds)
        {
            db.AttachmentReferences.Add(new AttachmentReference
            {
                AttachmentId = attachmentId,
                DraftId = draft.Id,
                CreatedAtUtc = clock.UtcNow
            });
        }

        var response = DraftMapping.ToResponse(draft, null);

        if (key is not null)
        {
            db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                CustomerId = command.CustomerId,
                Scope = scope,
                Key = key,
                RequestHash = inputHash,
                StatusCode = StatusCodes.Status200OK,
                ResponseJson = JourneyJson.Serialize(response),
                CreatedAtUtc = clock.UtcNow
            });
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PreconditionFailedException(ErrorCodes.PreconditionFailed);
        }
        catch (DbUpdateException ex) when (key is not null && JourneyDbErrors.IsUniqueViolation(ex, "IX_IdempotencyRecords"))
        {
            var stored = await db.IdempotencyRecords.AsNoTracking().FirstOrDefaultAsync(
                r => r.CustomerId == command.CustomerId && r.Scope == scope && r.Key == key, ct);

            if (stored is not null && stored.RequestHash == inputHash)
                return JourneyJson.Deserialize<DraftResponse>(stored.ResponseJson);

            throw new ConflictException(ErrorCodes.IdempotencyKeyReused);
        }

        return response;
    }

    private static int ParseIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
            throw new PreconditionRequiredException(ErrorCodes.PreconditionRequired);

        var tag = ifMatch.Trim();
        if (tag.StartsWith("W/", StringComparison.Ordinal)) tag = tag[2..];
        tag = tag.Trim('"');

        if (!int.TryParse(tag, out var version))
            throw new PreconditionFailedException(ErrorCodes.PreconditionFailed);

        return version;
    }
}

public sealed record DeleteDraftCommand(Guid CustomerId, Guid DraftId) : IRequest<Unit>;

public sealed class DeleteDraftCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteDraftCommand, Unit>
{
    public async Task<Unit> Handle(DeleteDraftCommand command, CancellationToken ct)
    {
        var draft = await db.DesignDrafts
            .FirstOrDefaultAsync(d => d.Id == command.DraftId && d.CustomerId == command.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.DraftNotFound);

        if (draft.Status == DraftStatus.Submitted)
            throw new ConflictException(ErrorCodes.DraftSubmitted);

        var references = await db.AttachmentReferences.Where(r => r.DraftId == draft.Id).ToListAsync(ct);
        db.AttachmentReferences.RemoveRange(references);
        db.DesignDrafts.Remove(draft);
        await db.SaveChangesAsync(ct);

        return Unit.Value;
    }
}

public sealed record SubmitDraftCommand(Guid CustomerId, Guid DraftId, string? IdempotencyKey)
    : IRequest<SubmitResponse>;

public sealed class SubmitDraftCommandHandler(IApplicationDbContext db, IDateTime clock)
    : IRequestHandler<SubmitDraftCommand, SubmitResponse>
{
    public async Task<SubmitResponse> Handle(SubmitDraftCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.IdempotencyKey))
            throw new BadRequestException(ErrorCodes.IdempotencyKeyRequired);

        var key = command.IdempotencyKey.Trim();
        var scope = $"POST:submit:{command.DraftId}";

        var draft = await db.DesignDrafts
            .FirstOrDefaultAsync(d => d.Id == command.DraftId && d.CustomerId == command.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.DraftNotFound);

        var inputHash = JourneyJson.Hash($"{draft.BriefJson}|{draft.CurrentStep}|{draft.Version}");

        var stored = await db.IdempotencyRecords.FirstOrDefaultAsync(
            r => r.CustomerId == command.CustomerId && r.Scope == scope && r.Key == key, ct);
        if (stored is not null)
        {
            if (stored.RequestHash != inputHash)
                throw new ConflictException(ErrorCodes.IdempotencyKeyReused);
            return JourneyJson.Deserialize<SubmitResponse>(stored.ResponseJson);
        }

        if (draft.Status == DraftStatus.Submitted)
            throw new ConflictException(ErrorCodes.DraftAlreadySubmitted);

        JsonObject? briefObject = null;
        if (!string.IsNullOrWhiteSpace(draft.BriefJson))
        {
            var node = JsonNode.Parse(draft.BriefJson);
            if (node is JsonObject obj) briefObject = obj;
        }

        var validator = new BriefValidator(db, command.CustomerId);
        var parsed = await validator.ValidateAsync(briefObject, forSubmit: true, ct);

        var profile = await db.MeasurementProfiles
            .FirstOrDefaultAsync(p => p.CustomerId == command.CustomerId, ct);

        string? measurementSnapshot = null;
        if (parsed.SizingMethod == BriefSizingMethod.Guided)
        {
            if (profile is null || profile.Method != MeasurementProfileMethod.Guided)
                throw JourneyValidation.Fail("brief.sizing.method",
                    "A saved guided measurement profile is required.");

            measurementSnapshot = JourneyJson.Serialize(new
            {
                method = "guided",
                unit = profile.Unit is null ? null : JourneyEnumText.ToApi(profile.Unit.Value),
                garment = profile.Garment,
                chest = profile.Chest,
                waist = profile.Waist,
                shoulder = profile.Shoulder,
                arm = profile.Arm,
                hips = profile.Hips,
                height = profile.Height
            });
        }
        else if (parsed.SizingMethod == BriefSizingMethod.Deferred)
        {
            // Deferred values are never disclosed to the designer.
            measurementSnapshot = JourneyJson.Serialize(new { method = "deferred" });
        }

        var now = clock.UtcNow;
        var request = new JourneyRequest
        {
            DraftId = draft.Id,
            CustomerId = command.CustomerId,
            DesignerId = parsed.DesignerId!.Value,
            Status = RequestStatus.Submitted,
            BriefSnapshotJson = draft.BriefJson!,
            MeasurementSnapshotJson = measurementSnapshot,
            DeadlineDate = parsed.DeadlineDate,
            BudgetPiasters = parsed.BudgetPiasters,
            CreatedAtUtc = now
        };

        var firstEvent = new JourneyRequestEvent
        {
            RequestId = request.Id,
            ActorRole = RequestActorRole.Customer,
            ActorId = command.CustomerId,
            FromStatus = RequestStatus.Submitted,
            ToStatus = RequestStatus.Submitted,
            CreatedAtUtc = now
        };

        var response = new SubmitResponse(
            request.Id, JourneyEnumText.ToApi(RequestStatus.Submitted), now, draft.Id);

        // EF InMemory (unit tests) has no transactions; PostgreSQL always runs this in one transaction.
        IDbContextTransaction? transaction = null;
        if (!string.Equals(db.Database.ProviderName, "Microsoft.EntityFrameworkCore.InMemory", StringComparison.Ordinal))
            transaction = await db.Database.BeginTransactionAsync(ct);

        try
        {
            db.JourneyRequests.Add(request);
            db.JourneyRequestEvents.Add(firstEvent);

            draft.Status = DraftStatus.Submitted;
            draft.SubmittedAtUtc = now;
            draft.UpdatedAtUtc = now;

            // Move draft references to the request so the files stay protected forever.
            var references = await db.AttachmentReferences.Where(r => r.DraftId == draft.Id).ToListAsync(ct);
            foreach (var reference in references)
            {
                reference.DraftId = null;
                reference.RequestId = request.Id;
            }

            db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                CustomerId = command.CustomerId,
                Scope = scope,
                Key = key,
                RequestHash = inputHash,
                StatusCode = StatusCodes.Status201Created,
                ResponseJson = JourneyJson.Serialize(response),
                CreatedAtUtc = now
            });

            await db.SaveChangesAsync(ct);

            if (transaction is not null)
                await transaction.CommitAsync(ct);

            return response;
        }
        catch (DbUpdateException ex) when (JourneyDbErrors.IsUniqueViolation(ex, "IX_JourneyRequests_DraftId"))
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            throw new ConflictException(ErrorCodes.DraftAlreadySubmitted);
        }
        catch (DbUpdateException ex) when (JourneyDbErrors.IsUniqueViolation(ex, "IX_IdempotencyRecords"))
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);

            var replay = await db.IdempotencyRecords.AsNoTracking().FirstOrDefaultAsync(
                r => r.CustomerId == command.CustomerId && r.Scope == scope && r.Key == key, ct);
            if (replay is not null && replay.RequestHash == inputHash)
                return JourneyJson.Deserialize<SubmitResponse>(replay.ResponseJson);

            throw new ConflictException(ErrorCodes.IdempotencyKeyReused);
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            throw;
        }
        finally
        {
            if (transaction is not null) await transaction.DisposeAsync();
        }
    }
}
