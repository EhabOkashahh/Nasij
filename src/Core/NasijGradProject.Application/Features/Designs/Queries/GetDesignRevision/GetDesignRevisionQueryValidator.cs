using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevision;

public sealed class GetDesignRevisionQueryValidator : AbstractValidator<GetDesignRevisionQuery>
{
    public GetDesignRevisionQueryValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
        RuleFor(x => x.RevisionId).NotEmpty();
    }
}
