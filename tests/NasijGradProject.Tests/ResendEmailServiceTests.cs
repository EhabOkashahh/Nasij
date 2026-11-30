using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NasijGradProject.Infrastructure.Email;

namespace NasijGradProject.Tests;

public class ResendEmailServiceTests
{
    [Fact]
    public async Task SendAsync_BareSenderAddress_PrefixesNasijDisplayName()
    {
        var handler = new CapturingHandler(HttpStatusCode.OK);
        var service = Create(handler, new Dictionary<string, string?>
        {
            ["RESEND_API_KEY"] = "re_test",
            ["EMAIL_FROM"] = "onboarding@resend.dev"
        });

        await service.SendAsync("recipient@example.com", "Your code", "<p>123456</p>", CancellationToken.None);

        handler.Bodies.Should().ContainSingle();
        using var json = JsonDocument.Parse(handler.Bodies[0]);
        json.RootElement.GetProperty("from").GetString().Should().Be("Nasij <onboarding@resend.dev>");
    }

    [Fact]
    public async Task SendAsync_DisplayNameAlreadyPresent_IsKeptAsIs()
    {
        var handler = new CapturingHandler(HttpStatusCode.OK);
        var service = Create(handler, new Dictionary<string, string?>
        {
            ["RESEND_API_KEY"] = "re_test",
            ["EMAIL_FROM"] = "Nasij Team <no-reply@nasij.com>"
        });

        await service.SendAsync("recipient@example.com", "Your code", "<p>123456</p>", CancellationToken.None);

        using var json = JsonDocument.Parse(handler.Bodies[0]);
        json.RootElement.GetProperty("from").GetString().Should().Be("Nasij Team <no-reply@nasij.com>");
    }

    [Fact]
    public async Task SendAsync_MissingApiKey_SkipsTheRequestWithoutThrowing()
    {
        var handler = new CapturingHandler(HttpStatusCode.OK);
        var service = Create(handler, new Dictionary<string, string?>());

        var act = () => service.SendAsync("recipient@example.com", "Your code", "<p>123456</p>", CancellationToken.None);

        await act.Should().NotThrowAsync();
        handler.Bodies.Should().BeEmpty();
    }

    [Fact]
    public async Task SendAsync_ResendRejectsRequest_DoesNotThrow()
    {
        var handler = new CapturingHandler(HttpStatusCode.Forbidden);
        var service = Create(handler, new Dictionary<string, string?>
        {
            ["RESEND_API_KEY"] = "re_test",
            ["EMAIL_FROM"] = "onboarding@resend.dev"
        });

        var act = () => service.SendAsync("recipient@example.com", "Your code", "<p>123456</p>", CancellationToken.None);

        await act.Should().NotThrowAsync();
        handler.Bodies.Should().ContainSingle();
    }

    private static ResendEmailService Create(HttpMessageHandler handler, Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        return new ResendEmailService(
            new HttpClient(handler),
            configuration,
            NullLogger<ResendEmailService>.Instance);
    }

    private sealed class CapturingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Bodies.Add(request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken));

            return new HttpResponseMessage(status)
            {
                Content = new StringContent("{\"id\":\"test\"}")
            };
        }
    }
}
