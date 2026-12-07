using FluentAssertions;
using NasijGradProject.Application.Features.Designers.Queries.GetPublicDesigners;

namespace NasijGradProject.Tests;

public class GetPublicDesignersQueryValidatorTests
{
    private readonly GetPublicDesignersQueryValidator _validator = new();

    [Fact]
    public void Validate_DefaultRequest_Passes()
    {
        var result = _validator.Validate(new GetPublicDesignersQuery(null, null, null));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(50)]
    public void Validate_LimitWithinRange_Passes(int limit)
    {
        var result = _validator.Validate(new GetPublicDesignersQuery(null, limit, null));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Validate_LimitOutsideRange_Fails(int limit)
    {
        var result = _validator.Validate(new GetPublicDesignersQuery(null, limit, null));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Limit");
    }

    [Fact]
    public void Validate_CategoryIdSupplied_Fails()
    {
        var result = _validator.Validate(new GetPublicDesignersQuery(null, 20, "jackets"));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CategoryId");
    }

    [Fact]
    public void Validate_InvalidCursor_Fails()
    {
        var result = _validator.Validate(new GetPublicDesignersQuery("bad", 20, null));
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Cursor");
    }
}
