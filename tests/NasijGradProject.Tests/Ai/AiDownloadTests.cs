using System.Security.Claims;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NasijGradProject.API.Controllers;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Features.Ai.Queries.DownloadMedia;
using NasijGradProject.Application.Features.Ai.Queries.GetMedia;
using NasijGradProject.Domain.Exceptions;
using NSubstitute;

namespace NasijGradProject.Tests.Ai;

public class AiDownloadTests
{
    [Fact]
    public async Task Handler_RejectsPathsOutsideOutputs_AndNeverCallsUpstream()
    {
        var client = Substitute.For<INasijAiClient>();
        var handler = new DownloadMediaQueryHandler(client);

        var ex = await FluentActions
            .Awaiting(() => handler.Handle(new DownloadMediaQuery("secrets/appsettings.json", null), CancellationToken.None))
            .Should().ThrowAsync<AiBadRequestException>();

        ex.Which.Detail.Should().Contain("outputs/").And.Contain("downloaded");

        await client.DidNotReceiveWithAnyArgs()
            .GetMediaAsync(default!, default, default);
    }

    [Fact]
    public async Task Handler_RejectsUnsupportedContentType()
    {
        var client = Substitute.For<INasijAiClient>();
        client.GetMediaAsync("outputs/a.bin", null, Arg.Any<CancellationToken>())
            .Returns(new AiMediaContent([1, 2, 3], "application/octet-stream"));

        var handler = new DownloadMediaQueryHandler(client);

        var ex = await FluentActions
            .Awaiting(() => handler.Handle(new DownloadMediaQuery("outputs/a.bin", null), CancellationToken.None))
            .Should().ThrowAsync<AiServiceUnavailableException>();

        ex.Which.Detail.Should().Contain("unsupported media type");
    }

    [Fact]
    public async Task Handler_RejectsOversizedAsset()
    {
        var client = Substitute.For<INasijAiClient>();
        client.GetMediaAsync("outputs/big.png", null, Arg.Any<CancellationToken>())
            .Returns(new AiMediaContent(new byte[AiMediaAccess.MaxMediaBytes + 1], "image/png"));

        var handler = new DownloadMediaQueryHandler(client);

        var ex = await FluentActions
            .Awaiting(() => handler.Handle(new DownloadMediaQuery("outputs/big.png", null), CancellationToken.None))
            .Should().ThrowAsync<AiServiceUnavailableException>();

        ex.Which.Detail.Should().Contain("32 MB").And.Contain("downloaded");
    }

    [Fact]
    public async Task Handler_ReturnsPngDownload_WithCorrectTypeAndFileName()
    {
        var client = Substitute.For<INasijAiClient>();
        client.GetMediaAsync("outputs/editorial_front_a1b2.png", "t=1", Arg.Any<CancellationToken>())
            .Returns(new AiMediaContent([1, 2, 3], "image/png"));

        var handler = new DownloadMediaQueryHandler(client);
        var result = await handler.Handle(new DownloadMediaQuery("outputs/editorial_front_a1b2.png", "t=1"), CancellationToken.None);

        result.ContentType.Should().Be("image/png");
        result.FileName.Should().Be("editorial_front_a1b2.png");
        result.Content.Should().HaveCount(3);
    }

    [Fact]
    public async Task Handler_ReturnsSvgDownload_WithCorrectTypeAndFileName()
    {
        var client = Substitute.For<INasijAiClient>();
        client.GetMediaAsync("outputs/front_sketch.svg", null, Arg.Any<CancellationToken>())
            .Returns(new AiMediaContent([9, 8], "image/svg+xml"));

        var handler = new DownloadMediaQueryHandler(client);
        var result = await handler.Handle(new DownloadMediaQuery("outputs/front_sketch.svg", null), CancellationToken.None);

        result.ContentType.Should().Be("image/svg+xml");
        result.FileName.Should().Be("front_sketch.svg");
    }

    [Fact]
    public void MediaFileNames_UsesExtensionMatchingContentType_AndFallback()
    {
        MediaFileNames.FromPath("outputs/no-extension", "image/png")
            .Should().Be("no-extension.png");
        // Unsafe filename chars are sanitized; '?' is also treated as a query separator and stripped.
        MediaFileNames.FromPath("outputs/weird*.svg", "image/svg+xml")
            .Should().Be("weird_.svg");
        MediaFileNames.FromPath("outputs/front.png?t=1", "image/png")
            .Should().Be("front.png");
        MediaFileNames.FromPath("outputs/../", "image/png")
            .Should().Be("download.png");
        MediaFileNames.FromPath("outputs/name.jpg", "image/png")
            .Should().Be("name.png");
    }

    [Fact]
    public async Task Controller_ReturnsAttachment_WithNosniff()
    {
        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Any<DownloadMediaQuery>(), Arg.Any<CancellationToken>())
            .Returns(new AiDownload([1, 2], "image/png", "front.png"));

        var controller = new AiDownloadController(sender)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        controller.HttpContext.Request.QueryString = new QueryString("?t=1");
        controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, "Designer")], "test"));

        var action = await controller.Download("outputs/front.png", CancellationToken.None);

        var file = action.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("image/png");
        file.FileDownloadName.Should().Be("front.png");
        file.FileContents.Should().Equal([1, 2]);
        controller.Response.Headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");

        await sender.Received(1).Send(
            Arg.Is<DownloadMediaQuery>(q => q.Path == "outputs/front.png" && q.Query == "t=1"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void DownloadRoute_RequiresDesigner_AndIsNotPublic()
    {
        typeof(AiDownloadController)
            .GetCustomAttributes(typeof(AllowAnonymousAttribute), true)
            .Should().BeEmpty();

        typeof(AiDownloadController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .Should().Contain(attribute => attribute.Policy == "DesignerOnly");

        typeof(AiDownloadController)
            .GetCustomAttributes(typeof(RouteAttribute), true)
            .Cast<RouteAttribute>()
            .Single()
            .Template
            .Should().Be("api/v1/ai/download");

        // Existing public media proxy stays public / inline.
        typeof(AiMediaController)
            .GetCustomAttributes(typeof(AllowAnonymousAttribute), true)
            .Should().NotBeEmpty();
    }
}
