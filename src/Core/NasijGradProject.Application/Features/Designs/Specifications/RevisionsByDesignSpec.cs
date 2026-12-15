using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Designs.Specifications;

/// <summary>All revisions of one design, ordered oldest revision number first.</summary>
public sealed class RevisionsByDesignSpec : Specifications<Guid, DesignRevision>
{
    public RevisionsByDesignSpec(Guid designId)
        : base(x => x.DesignId == designId)
    {
        OrderBy(x => x.RevisionNumber).ThenBy(x => x.Id);
    }
}
