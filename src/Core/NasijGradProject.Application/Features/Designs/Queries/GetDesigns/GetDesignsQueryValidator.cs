using FluentValidation;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesigns;

public sealed class GetDesignsQueryValidator : AbstractValidator<GetDesignsQuery>
{
    public GetDesignsQueryValidator()
    {
        RuleFor(x => x.DesignerId).NotEmpty();
        RuleFor(x => x.Search).MaximumLength(150);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status is not null);
        RuleFor(x => x.PageIndex).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
