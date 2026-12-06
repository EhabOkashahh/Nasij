using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Designs.Commands.CreateDesign;

public sealed class CreateDesignCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateDesignCommand, DesignResponse>
{
    public async Task<DesignResponse> Handle(CreateDesignCommand request, CancellationToken cancellationToken)
    {
        var design = new Design
        {
            DesignerId = request.DesignerId,
            Title = request.Title.Trim(),
            Description = Normalize(request.Description),
            Status = Domain.Enums.DesignStatus.Active
        };

        var revisions = new List<DesignRevision>();

        if (request.Spec is not null)
        {
            var revision = new DesignRevision
            {
                DesignId = design.Id,
                RevisionNumber = 1,
                SpecJson = DesignSpec.Serialize(request.Spec),
                Notes = Normalize(request.Notes),
                FrontPngUrl = request.FrontPngUrl,
                FrontSvgUrl = request.FrontSvgUrl,
                BackPngUrl = request.BackPngUrl,
                BackSvgUrl = request.BackSvgUrl,
                FrontEditorialFlatUrl = request.FrontEditorialFlatUrl,
                BackEditorialFlatUrl = request.BackEditorialFlatUrl
            };

            design.CurrentRevisionId = revision.Id;
            revisions.Add(revision);
        }

        db.Designs.Add(design);
        if (revisions.Count > 0)
            db.DesignRevisions.AddRange(revisions);

        await db.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(design, revisions);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
