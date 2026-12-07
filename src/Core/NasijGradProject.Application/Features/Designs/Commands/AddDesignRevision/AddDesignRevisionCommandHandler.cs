using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.AddDesignRevision;

public sealed class AddDesignRevisionCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<AddDesignRevisionCommand, DesignRevisionResponse>
{
    public async Task<DesignRevisionResponse> Handle(
        AddDesignRevisionCommand request,
        CancellationToken cancellationToken)
    {
        var spec = new DesignByIdSpec(request.DesignId, request.DesignerId);

        var design = await unitOfWork.GetRepository<Guid, Design>()
            .GetAsync(spec, cancellationToken, changeTracker: true)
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

        await unitOfWork.GetRepository<Guid, DesignRevision>()
            .AddAsync(revision, cancellationToken);

        design.CurrentRevisionId = revision.Id;
        design.Status = DesignStatus.Active;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(revision);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
