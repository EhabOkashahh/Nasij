using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Journey.Requests;

internal static class RequestMapping
{
    public static DesignRequestDetailResponse ToDetail(JourneyRequest request) => new(
        request.Id,
        request.DraftId,
        request.DesignerId,
        JourneyEnumText.ToApi(request.Status),
        JourneyJson.Element(request.BriefSnapshotJson)!.Value,
        JourneyJson.Element(request.MeasurementSnapshotJson),
        request.DeadlineDate,
        request.BudgetPiasters,
        request.CreatedAtUtc,
        request.UpdatedAtUtc ?? request.CreatedAtUtc);

    public static RequestEventResponse ToEvent(JourneyRequestEvent ev) => new(
        ev.Id,
        JourneyEnumText.ToApi(ev.ActorRole),
        ev.ActorId,
        JourneyEnumText.ToApi(ev.FromStatus),
        JourneyEnumText.ToApi(ev.ToStatus),
        ev.Note,
        ev.CreatedAtUtc);
}

public sealed record ListRequestsQuery(Guid CustomerId, int PageIndex, int PageSize)
    : IRequest<PaginatedResponse<DesignRequestSummaryResponse>>;

public sealed class ListRequestsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListRequestsQuery, PaginatedResponse<DesignRequestSummaryResponse>>
{
    public async Task<PaginatedResponse<DesignRequestSummaryResponse>> Handle(
        ListRequestsQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = JourneyPaging.Check(request.PageIndex, request.PageSize);

        var query = db.JourneyRequests.Where(r => r.CustomerId == request.CustomerId);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var data = rows
            .Select(r => new DesignRequestSummaryResponse(
                r.Id,
                r.DesignerId,
                JourneyJson.ReadString(r.BriefSnapshotJson, "garment"),
                JourneyEnumText.ToApi(r.Status),
                r.DeadlineDate,
                r.BudgetPiasters,
                r.CreatedAtUtc))
            .ToList();

        return new PaginatedResponse<DesignRequestSummaryResponse>(pageIndex, pageSize, total, data);
    }
}

public sealed record GetRequestQuery(Guid CustomerId, Guid RequestId) : IRequest<DesignRequestDetailResponse>;

public sealed class GetRequestQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetRequestQuery, DesignRequestDetailResponse>
{
    public async Task<DesignRequestDetailResponse> Handle(GetRequestQuery request, CancellationToken ct)
    {
        var entity = await db.JourneyRequests
            .FirstOrDefaultAsync(r => r.Id == request.RequestId && r.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.RequestNotFound);

        return RequestMapping.ToDetail(entity);
    }
}

public sealed record GetRequestEventsQuery(Guid CustomerId, Guid RequestId) : IRequest<IReadOnlyList<RequestEventResponse>>;

public sealed class GetRequestEventsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetRequestEventsQuery, IReadOnlyList<RequestEventResponse>>
{
    public async Task<IReadOnlyList<RequestEventResponse>> Handle(
        GetRequestEventsQuery request, CancellationToken ct)
    {
        var owned = await db.JourneyRequests
            .AnyAsync(r => r.Id == request.RequestId && r.CustomerId == request.CustomerId, ct);
        if (!owned)
            throw new NotFoundException(ErrorCodes.RequestNotFound);

        var events = await db.JourneyRequestEvents
            .Where(e => e.RequestId == request.RequestId)
            .OrderBy(e => e.CreatedAtUtc)
            .ThenBy(e => e.Id)
            .ToListAsync(ct);

        return events.Select(RequestMapping.ToEvent).ToList();
    }
}

public sealed record CancelRequestCommand(Guid CustomerId, Guid RequestId) : IRequest<DesignRequestDetailResponse>;

public sealed class CancelRequestCommandHandler(IApplicationDbContext db, IDateTime clock)
    : IRequestHandler<CancelRequestCommand, DesignRequestDetailResponse>
{
    public async Task<DesignRequestDetailResponse> Handle(CancelRequestCommand command, CancellationToken ct)
    {
        var request = await db.JourneyRequests
            .FirstOrDefaultAsync(r => r.Id == command.RequestId && r.CustomerId == command.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.RequestNotFound);

        var ev = JourneyTransitions.Apply(
            request, RequestActorRole.Customer, command.CustomerId, RequestStatus.Cancelled, null, clock.UtcNow);
        db.JourneyRequestEvents.Add(ev);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another transition won the race (for example a designer accept).
            throw new ConflictException(ErrorCodes.InvalidStatusTransition);
        }

        return RequestMapping.ToDetail(request);
    }
}
