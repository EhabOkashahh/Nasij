using FluentAssertions;
using NasijGradProject.Application.Features.Creations.Queries.GetPublicCreations;

namespace NasijGradProject.Tests;

public class GetPublicCreationsQueryValidatorTests
{
    private readonly GetPublicCreationsQueryValidator _validator = new();

    [Fact]
    public void Validate_DefaultRequest_Passes()
    {
        var result = _validator.Validate(new GetPublicCreationsQuery(null, null, null));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(50)]
    public void Validate_LimitWithinRange_Passes(int limit)
    {
        var result = _validator.Validate(new GetPublicCreationsQuery(null, limit, null));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Validate_LimitOutsideRange_Fails(int limit)
    {
        var result = _validator.Validate(new GetPublicCreationsQuery(null, limit, null));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Limit");
    }

    [Fact]
    public void Validate_CategoryIdSupplied_Fails()
    {
        var result = _validator.Validate(new GetPublicCreationsQuery(null, 20, "jackets"));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CategoryId");
    }

    [Fact]
    public void Validate_InvalidCursor_Fails()
    {
        var result = _validator.Validate(new GetPublicCreationsQuery("bad", 20, null));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Cursor");
    }
}
