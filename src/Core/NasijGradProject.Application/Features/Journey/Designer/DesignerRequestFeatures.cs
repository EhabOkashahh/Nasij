using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
using NasijGradProject.Application.Features.Journey.Requests;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Journey.DesignerRequests;

internal static class DesignerRequestMapping
{
    public static DesignerRequestDetailResponse ToDetail(JourneyRequest request) => new(
        request.Id,
        JourneyEnumText.ToApi(request.Status),
        JourneyJson.Element(request.BriefSnapshotJson)!.Value,
        JourneyJson.Element(request.MeasurementSnapshotJson),
        request.DeadlineDate,
        request.BudgetPiasters,
        request.CreatedAtUtc,
        request.UpdatedAtUtc ?? request.CreatedAtUtc);
}

public sealed record ListDesignerRequestsQuery(Guid DesignerId, string? Status, int PageIndex, int PageSize)
    : IRequest<PaginatedResponse<DesignerRequestSummaryResponse>>;

public sealed class ListDesignerRequestsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListDesignerRequestsQuery, PaginatedResponse<DesignerRequestSummaryResponse>>
{
    public async Task<PaginatedResponse<DesignerRequestSummaryResponse>> Handle(
        ListDesignerRequestsQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = JourneyPaging.Check(request.PageIndex, request.PageSize);

        RequestStatus? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!JourneyEnumText.TryParse<RequestStatus>(request.Status.Trim(), out var parsed))
                throw JourneyValidation.Fail("status", "status is not a known request status.");
            status = parsed;
        }

        var query = db.JourneyRequests.Where(r => r.DesignerId == request.DesignerId);
        if (status is not null)
            query = query.Where(r => r.Status == status.Value);

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var data = rows
            .Select(r => new DesignerRequestSummaryResponse(
                r.Id,
                JourneyEnumText.ToApi(r.Status),
                JourneyJson.ReadString(r.BriefSnapshotJson, "garment"),
                r.DeadlineDate,
                r.BudgetPiasters,
                r.CreatedAtUtc))
            .ToList();

        return new PaginatedResponse<DesignerRequestSummaryResponse>(pageIndex, pageSize, total, data);
    }
}

public sealed record GetDesignerRequestQuery(Guid DesignerId, Guid RequestId)
    : IRequest<DesignerRequestDetailResponse>;

public sealed class GetDesignerRequestQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignerRequestQuery, DesignerRequestDetailResponse>
{
    public async Task<DesignerRequestDetailResponse> Handle(GetDesignerRequestQuery request, CancellationToken ct)
    {
        var entity = await db.JourneyRequests
            .FirstOrDefaultAsync(r => r.Id == request.RequestId && r.DesignerId == request.DesignerId, ct)
            ?? throw new NotFoundException(ErrorCodes.RequestNotFound);

        return DesignerRequestMapping.ToDetail(entity);
    }
}

public sealed record RecordDesignerEventCommand(
    Guid DesignerId,
    Guid RequestId,
    DesignerTransitionRequest Request) : IRequest<RequestEventResponse>;

public sealed class RecordDesignerEventCommandHandler(IApplicationDbContext db, IDateTime clock)
    : IRequestHandler<RecordDesignerEventCommand, RequestEventResponse>
{
    public async Task<RequestEventResponse> Handle(RecordDesignerEventCommand command, CancellationToken ct)
    {
        var raw = command.Request.Transition?.Trim();
        if (raw is null || !JourneyEnumText.TryParse<RequestStatus>(raw, out var target) ||
            target is not (RequestStatus.InReview or RequestStatus.NeedsClarification or RequestStatus.Accepted
                or RequestStatus.Declined))
            throw JourneyValidation.Fail("transition",
                "transition must be inReview, needsClarification, accepted or declined.");

        var note = command.Request.Note?.Trim();
        if (note is { Length: > 1000 })
            throw JourneyValidation.Fail("note", "note must be 1000 characters or fewer.");

        var request = await db.JourneyRequests
            .FirstOrDefaultAsync(r => r.Id == command.RequestId && r.DesignerId == command.DesignerId, ct)
            ?? throw new NotFoundException(ErrorCodes.RequestNotFound);

        var ev = JourneyTransitions.Apply(
            request, RequestActorRole.Designer, command.DesignerId, target, string.IsNullOrWhiteSpace(note) ? null : note,
            clock.UtcNow);
        db.JourneyRequestEvents.Add(ev);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The customer cancelled (or another designer action won). Exactly one winner.
            throw new ConflictException(ErrorCodes.InvalidStatusTransition);
        }

        return RequestMapping.ToEvent(ev);
    }
}
