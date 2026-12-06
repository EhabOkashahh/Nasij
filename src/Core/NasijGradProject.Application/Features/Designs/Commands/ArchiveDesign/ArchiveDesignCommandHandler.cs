using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.ArchiveDesign;

public sealed class ArchiveDesignCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ArchiveDesignCommand, DesignResponse>
{
    public async Task<DesignResponse> Handle(ArchiveDesignCommand request, CancellationToken cancellationToken)
    {
        var design = await db.Designs
            .Include(x => x.Revisions)
            .FirstOrDefaultAsync(x => x.Id == request.DesignId && x.DesignerId == request.DesignerId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignNotFound);

        if (design.Status != DesignStatus.Archived)
        {
            design.Status = DesignStatus.Archived;
            await db.SaveChangesAsync(cancellationToken);
        }

        return DesignMappings.ToResponse(design, design.Revisions);
    }
}
