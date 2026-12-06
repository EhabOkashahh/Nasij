using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.AddDesignRevision;

public sealed class AddDesignRevisionCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AddDesignRevisionCommand, DesignRevisionResponse>
{
    public async Task<DesignRevisionResponse> Handle(
        AddDesignRevisionCommand request,
        CancellationToken cancellationToken)
    {
        var design = await db.Designs
            .Include(x => x.Revisions)
            .FirstOrDefaultAsync(x => x.Id == request.DesignId && x.DesignerId == request.DesignerId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignNotFound);

        if (design.Status == DesignStatus.Archived)
            throw new ConflictException(ErrorCodes.DesignArchived);

        var nextNumber = design.Revisions.Count == 0
            ? 1
            : design.Revisions.Max(revision => revision.RevisionNumber) + 1;

        var revision = new DesignRevision
        {
            DesignId = design.Id,
            RevisionNumber = nextNumber,
            SpecJson = DesignSpec.Serialize(request.Spec),
            Notes = Normalize(request.Notes),
            Instruction = Normalize(request.Instruction),
            EngineUsed = Normalize(request.EngineUsed),
            FrontPngUrl = request.FrontPngUrl,
            FrontSvgUrl = request.FrontSvgUrl,
            BackPngUrl = request.BackPngUrl,
            BackSvgUrl = request.BackSvgUrl,
            FrontEditorialFlatUrl = request.FrontEditorialFlatUrl,
            BackEditorialFlatUrl = request.BackEditorialFlatUrl
        };

        db.DesignRevisions.Add(revision);
        design.CurrentRevisionId = revision.Id;
        design.Status = DesignStatus.Active;

        await db.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(revision);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
