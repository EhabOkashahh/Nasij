using FluentValidation;

namespace NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;

public sealed class GetCustomerHomeQueryValidator : AbstractValidator<GetCustomerHomeQuery>
{
    public GetCustomerHomeQueryValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
    }
}
