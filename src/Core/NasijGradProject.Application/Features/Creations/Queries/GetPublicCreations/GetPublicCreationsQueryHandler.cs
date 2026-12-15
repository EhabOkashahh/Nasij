using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Pagination;
using NasijGradProject.Application.Features.CustomerHome.Dtos;
using NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;
using NasijGradProject.Application.Features.CustomerHome.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Creations.Queries.GetPublicCreations;

public sealed class GetPublicCreationsQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetPublicCreationsQuery, CursorPageResponse<CreationCardDto>>
{
    public async Task<CursorPageResponse<CreationCardDto>> Handle(GetPublicCreationsQuery request, CancellationToken cancellationToken)
    {
        var limit = CursorPagination.NormalizeLimit(request.Limit);
        CreationCursor? cursor = null;
        if (!string.IsNullOrWhiteSpace(request.Cursor))
            CursorToken.TryDecode(request.Cursor, out cursor);

        // PortfolioItems have no publish-status column in current schema. We only expose items that:
        // - have an absolute HTTPS cover URL (contract requires coverUrl)
        // - belong to an active designer account
        // URL validity is filtered in-memory (not SQL-translatable). Keyset pagination uses
        // (CreatedAtUtc desc, Id desc) and remains stable/deduped.
        var repository = unitOfWork.GetRepository<Guid, PortfolioItem>();

        var pageItems = new List<(CreationCardDto Dto, DateTime CreatedAtUtc, Guid Id)>(limit);
        DateTime? anchorCreatedAtUtc = cursor?.CreatedAtUtc;
        Guid? anchorId = cursor?.Id;
        const int batchSize = 50;
        bool sourceExhausted = false;

        while (pageItems.Count < limit && !sourceExhausted)
        {
            // Criteria + ordering come from the specification; BuildQuery leaves the
            // batch size to this loop, so keyset semantics are unchanged.
            var spec = new PublicPortfolioItemsSpec(anchorCreatedAtUtc, anchorId);
            var query = repository.BuildQuery(spec);

            var batch = await query
                .Take(batchSize)
                .Select(p => new
                {
                    p.Id,
                    p.Title,
                    p.FilePath,
                    p.CreatedAtUtc,
                    DesignerId = p.Designer.Id,
                    DesignerName = p.Designer.Name
                })
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
                break;

            foreach (var row in batch)
            {
                anchorCreatedAtUtc = row.CreatedAtUtc;
                anchorId = row.Id;

                if (!GetCustomerHomeQueryHandler.IsAbsoluteHttpsUrl(row.FilePath))
                    continue;

                pageItems.Add((new CreationCardDto(
                    row.Id.ToString(),
                    row.Title,
                    row.FilePath!,
                    row.DesignerId.ToString(),
                    row.DesignerName), row.CreatedAtUtc, row.Id));

                if (pageItems.Count == limit)
                    break;
            }

            if (batch.Count < batchSize)
                sourceExhausted = true;
        }

        string? nextCursor = null;
        if (pageItems.Count == limit)
        {
            // Probe from last included item to determine if another valid item exists.
            var probeAnchorAt = pageItems[^1].CreatedAtUtc;
            var probeAnchorId = pageItems[^1].Id;
            var hasMore = false;
            var probeExhausted = false;

            while (!hasMore && !probeExhausted)
            {
                var probeSpec = new PublicPortfolioItemsSpec(probeAnchorAt, probeAnchorId);
                var probeBatch = await repository.BuildQuery(probeSpec)
                    .Take(batchSize)
                    .Select(p => new
                    {
                        p.Id,
                        p.FilePath,
                        p.CreatedAtUtc
                    })
                    .ToListAsync(cancellationToken);

                if (probeBatch.Count == 0)
                    break;

                foreach (var row in probeBatch)
                {
                    probeAnchorAt = row.CreatedAtUtc;
                    probeAnchorId = row.Id;
                    if (GetCustomerHomeQueryHandler.IsAbsoluteHttpsUrl(row.FilePath))
                    {
                        hasMore = true;
                        break;
                    }
                }

                if (probeBatch.Count < batchSize)
                    probeExhausted = true;
            }

            if (hasMore)
            {
                var last = pageItems[^1];
                nextCursor = CursorToken.Encode(new CreationCursor(last.CreatedAtUtc, last.Id));
            }
        }

        return new CursorPageResponse<CreationCardDto>(pageItems.Select(x => x.Dto).ToList(), nextCursor);
    }
}
