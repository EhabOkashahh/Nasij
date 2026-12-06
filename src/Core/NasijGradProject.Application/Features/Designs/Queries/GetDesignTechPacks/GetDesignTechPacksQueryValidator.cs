using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignTechPacks;

public sealed class GetDesignTechPacksQueryValidator : AbstractValidator<GetDesignTechPacksQuery>
{
    public GetDesignTechPacksQueryValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.DesignId).NotEmpty();
    }
}
