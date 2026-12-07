using FluentAssertions;
using NasijGradProject.Application.Common.Pagination;
using NasijGradProject.Application.Features.Designers.Queries.GetPublicDesigners;

namespace NasijGradProject.Tests;

public class CursorTokenTests
{
    [Fact]
    public void Encode_ThenDecode_RoundTripsPayload()
    {
        var payload = new DesignerCursor("Laila Ahmed", Guid.NewGuid());

        var token = CursorToken.Encode(payload);
        var ok = CursorToken.TryDecode<DesignerCursor>(token, out var decoded);

        ok.Should().BeTrue();
        decoded.Should().Be(payload);
    }

    [Fact]
    public void TryDecode_InvalidCursor_ReturnsFalse()
    {
        var ok = CursorToken.TryDecode<DesignerCursor>("not-a-cursor", out var decoded);

        ok.Should().BeFalse();
        decoded.Should().BeNull();
    }

    [Fact]
    public void TryDecode_EmptyCursor_ReturnsFalse()
    {
        CursorToken.TryDecode<DesignerCursor>("", out var decoded).Should().BeFalse();
        decoded.Should().BeNull();
    }
}
