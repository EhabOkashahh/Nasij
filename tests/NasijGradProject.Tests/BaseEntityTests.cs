using FluentAssertions;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Tests;

public class BaseEntityTests
{
    [Fact]
    public void NewEntity_HasIdAndCreatedAtUtc()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        var customer = new Customer();

        customer.Id.Should().NotBeEmpty();
        customer.CreatedAtUtc.Should().BeAfter(before);
        customer.UpdatedAtUtc.Should().BeNull();
    }
}
