using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Designs.Specifications;

/// <summary>
/// One revision of one design, scoped to its owning designer. The design navigation is
/// loaded because callers read its status / designer id.
/// </summary>
public sealed class DesignRevisionByIdSpec : Specifications<Guid, DesignRevision>
{
    public DesignRevisionByIdSpec(Guid revisionId, Guid designId, Guid designerId)
        : base(x => x.Id == revisionId &&
                    x.DesignId == designId &&
                    x.Design.DesignerId == designerId)
    {
        AddInclude(query => query.Include(x => x.Design));
    }
}
