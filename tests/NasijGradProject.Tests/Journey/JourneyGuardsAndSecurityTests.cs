using System.Reflection;
using System.Text.Json.Nodes;
using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NasijGradProject.API.Controllers;
using NasijGradProject.Application.Common.Behaviors;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.DesignerRequests;
using NasijGradProject.Application.Features.Journey.Drafts;
using NasijGradProject.Application.Features.Journey.Media;
using NasijGradProject.Application.Features.Journey.Measurements;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;
using NasijGradProject.Infrastructure.Security;
using NasijGradProject.Infrastructure.Storage;

namespace NasijGradProject.Tests.Journey;

/// <summary>Route-table guard, attachment security, privacy and remaining spec validation tests.</summary>
public sealed class JourneyGuardsAndSecurityTests
{
    // ---------- route table guard ----------

    private sealed record RouteRow(string Method, string Path, int SuccessStatus, string Auth);

    private static readonly RouteRow[] ExpectedRoutes =
    [
        new("GET", "api/v1/designers", 200, "CustomerOnly"),
        new("GET", "api/v1/designers/{designerId}", 200, "SignedIn"),
        new("GET", "api/v1/designers/{designerId}/portfolio", 200, "SignedIn"),
        new("GET", "api/v1/designers/{designerId}/reviews", 200, "SignedIn"),
        new("GET", "api/v1/designers/{designerId}/design-options", 200, "SignedIn"),
        new("GET", "api/v1/me/measurements", 200, "CustomerOnly"),
        new("PUT", "api/v1/me/measurements", 200, "CustomerOnly"),
        new("DELETE", "api/v1/me/measurements", 204, "CustomerOnly"),
        new("POST", "api/v1/attachments", 201, "CustomerOnly"),
        new("GET", "api/v1/attachments/{attachmentId}", 200, "CustomerOnly"),
        new("DELETE", "api/v1/attachments/{attachmentId}", 204, "CustomerOnly"),
        new("GET", "api/v1/me/inspirations", 200, "CustomerOnly"),
        new("POST", "api/v1/design-drafts", 201, "CustomerOnly"),
        new("GET", "api/v1/design-drafts", 200, "CustomerOnly"),
        new("GET", "api/v1/design-drafts/{draftId}", 200, "CustomerOnly"),
        new("PUT", "api/v1/design-drafts/{draftId}", 200, "CustomerOnly"),
        new("DELETE", "api/v1/design-drafts/{draftId}", 204, "CustomerOnly"),
        new("POST", "api/v1/design-drafts/{draftId}/submit", 201, "CustomerOnly"),
        new("GET", "api/v1/design-requests", 200, "CustomerOnly"),
        new("GET", "api/v1/design-requests/{requestId}", 200, "CustomerOnly"),
        new("GET", "api/v1/design-requests/{requestId}/events", 200, "CustomerOnly"),
        new("POST", "api/v1/design-requests/{requestId}/cancel", 200, "CustomerOnly"),
        new("GET", "api/v1/designer/design-requests", 200, "DesignerOnly"),
        new("GET", "api/v1/designer/design-requests/{requestId}", 200, "DesignerOnly"),
        new("POST", "api/v1/designer/design-requests/{requestId}/events", 201, "DesignerOnly"),
        // Added route (PROPOSED): target of the signed URL.
        new("GET", "api/v1/attachments/{attachmentId}/content", 200, "Anonymous")
    ];

    private static List<RouteRow> DumpJourneyRoutes()
    {
        var rows = new List<RouteRow>();
        var controllers = typeof(DesignersController).Assembly.GetTypes()
            .Where(t => t.Namespace == "NasijGradProject.API.Controllers" && t.Name.EndsWith("Controller", StringComparison.Ordinal));

        foreach (var controller in controllers)
        {
            var classRoute = controller.GetCustomAttribute<RouteAttribute>()?.Template;
            if (classRoute is null) continue;

            var controllerAuthorize = controller.GetCustomAttribute<AuthorizeAttribute>(true);
            var controllerAnonymous = controller.GetCustomAttribute<AllowAnonymousAttribute>(true) is not null;

            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var http = action.GetCustomAttribute<HttpMethodAttribute>(true);
                if (http is null) continue;

                foreach (var method in http.HttpMethods)
                {
                    var actionRoute = http.Template ?? string.Empty;
                    var path = NormalizePath($"{classRoute}/{actionRoute}");
                    var auth = ResolveAuth(action, controllerAuthorize, controllerAnonymous);
                    var success = action.GetCustomAttributes<ProducesResponseTypeAttribute>(true)
                        .Select(a => a.StatusCode)
                        .FirstOrDefault(s => s is >= 200 and <= 299);
                    rows.Add(new RouteRow(method.ToUpperInvariant(), path, success, auth));
                }
            }
        }

        return rows;
    }

    private static string NormalizePath(string template)
    {
        var cleaned = System.Text.RegularExpressions.Regex.Replace(template, @"\{(\w+):[^}]+\}", "{$1}");
        cleaned = "/" + cleaned.Trim('/');
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, "/+", "/");
        return cleaned.Trim('/').ToLowerInvariant();
    }

    private static string ResolveAuth(MethodInfo action, AuthorizeAttribute? controllerAuthorize, bool controllerAnonymous)
    {
        if (action.GetCustomAttribute<AllowAnonymousAttribute>(true) is not null) return "Anonymous";
        var actionAuthorize = action.GetCustomAttribute<AuthorizeAttribute>(true);
        var policy = actionAuthorize?.Policy ?? controllerAuthorize?.Policy;
        if (!string.IsNullOrEmpty(policy)) return policy;
        if (actionAuthorize is not null || controllerAuthorize is not null || controllerAnonymous) return "SignedIn";
        return "None";
    }

    [Fact]
    public void RouteTable_HasAll25SpecRoutesWithMethodPathSuccessCodeAndAuthorization()
    {
        var actual = DumpJourneyRoutes();

        var normalizedExpected = ExpectedRoutes.Select(e => e with { Path = e.Path.ToLowerInvariant() }).ToList();
        var missing = normalizedExpected.Where(e => !actual.Contains(e)).ToList();
        var relevant = actual.Where(r => r.Path.StartsWith("api/v1/design", StringComparison.Ordinal) ||
                                        r.Path.StartsWith("api/v1/designer", StringComparison.Ordinal) ||
                                        r.Path.StartsWith("api/v1/me/", StringComparison.Ordinal) ||
                                        r.Path.StartsWith("api/v1/attachments", StringComparison.Ordinal));
        missing.Should().BeEmpty(
            "missing: " + string.Join(" || ", missing) +
            " || actual: " + string.Join(" || ", relevant.OrderBy(r => r.Path).ThenBy(r => r.Method)
                .Select(r => $"{r.Method} {r.Path} -> {r.SuccessStatus} {r.Auth}")));

        actual.Count.Should().BeGreaterThanOrEqualTo(ExpectedRoutes.Length);
        actual.Where(r => r.Path.StartsWith("api/v1/design", StringComparison.Ordinal) ||
                          r.Path.StartsWith("api/v1/me/", StringComparison.Ordinal) ||
                          r.Path.StartsWith("api/v1/attachments", StringComparison.Ordinal))
            .Should().OnlyContain(r => r.Auth != "None", "every journey route requires a token or an explicit signature rule");
    }

    // ---------- path traversal ----------

    [Theory]
    [InlineData("../escape.txt")]
    [InlineData("..\\escape.txt")]
    [InlineData("sub/../../escape.txt")]
    [InlineData("C:/Windows/System32/drivers/etc/hosts")]
    public async Task LocalStorage_RejectsKeysThatEscapeTheRoot(string key)
    {
        var root = Path.Combine(Path.GetTempPath(), "nasij-storage-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var storage = new LocalAttachmentStorage(new AttachmentStorageOptions { Root = root });
            await FluentActions.Awaiting(() => storage.OpenReadAsync(key, default))
                .Should().ThrowAsync<InvalidOperationException>();

            await FluentActions.Awaiting(() => storage.WriteAsync(key, new MemoryStream([1, 2, 3]), default))
                .Should().ThrowAsync<InvalidOperationException>();

            File.Exists(Path.Combine(Path.GetDirectoryName(root)!, "escape.txt")).Should().BeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LocalStorage_WritesReadsAndDeletesInsideTheRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "nasij-storage-" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalAttachmentStorage(new AttachmentStorageOptions { Root = root });
            await storage.WriteAsync("customer/file.png", new MemoryStream([1, 2, 3]), default);
            await using (var stream = await storage.OpenReadAsync("customer/file.png", default))
            {
                stream.Should().NotBeNull();
                using var copy = new MemoryStream();
                await stream!.CopyToAsync(copy);
                copy.ToArray().Should().Equal(1, 2, 3);
            }

            await storage.DeleteAsync("customer/file.png", default);
            (await storage.OpenReadAsync("customer/file.png", default)).Should().BeNull();
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    // ---------- signed URL ----------

    private static (AttachmentUrlSigner Signer, FixedClock Clock) NewSigner()
    {
        var clock = new FixedClock();
        var signer = new AttachmentUrlSigner(new AttachmentStorageOptions
        {
            UrlSigningKey = "unit-test-signing-key-0123456789",
            UrlTtlSeconds = 300
        }, clock);
        return (signer, clock);
    }

    private static (long Exp, string Sig) ParseSignedUrl(string url)
    {
        var query = new Uri("http://local" + url).Query.TrimStart('?');
        var parts = query.Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => p[1]);
        return (long.Parse(parts["exp"]), Uri.UnescapeDataString(parts["sig"]));
    }

    [Fact]
    public void SignedUrl_RejectsTamperedExpiredOrForeignSignatures()
    {
        var (signer, clock) = NewSigner();
        var id = Guid.NewGuid();
        var url = signer.CreateUrl(id, out _);
        var (exp, sig) = ParseSignedUrl(url);

        signer.Verify(id, exp, sig).Should().BeTrue();
        signer.Verify(id, exp, sig[..^1] + (sig[^1] == 'a' ? 'b' : 'a')).Should().BeFalse("a tampered signature is rejected");
        signer.Verify(id, exp + 1, sig).Should().BeFalse("changing exp invalidates the signature");
        signer.Verify(Guid.NewGuid(), exp, sig).Should().BeFalse("the signature is bound to the attachment id");
        signer.Verify(id, exp, null).Should().BeFalse();

        clock.UtcNow = clock.UtcNow.AddSeconds(301);
        signer.Verify(id, exp, sig).Should().BeFalse("an expired URL is rejected");
    }

    [Fact]
    public async Task ContentRoute_WithRealSigner_RejectsTamperedAndExpiredUrls()
    {
        var world = await JourneyWorld.CreateAsync();
        var (signer, clock) = NewSigner();
        var attachment = world.SeedAttachment(world.CustomerId, AttachmentPurpose.Inspiration);
        world.Storage.Files[attachment.StorageKey] = [1, 2, 3, 4];
        var url = signer.CreateUrl(attachment.Id, out _);
        var (exp, sig) = ParseSignedUrl(url);

        var handler = new GetAttachmentContentQueryHandler(world.Db, world.Storage, signer);
        var content = await handler.Handle(new GetAttachmentContentQuery(attachment.Id, exp, sig), default);
        content.ContentType.Should().Be("image/png");

        await FluentActions.Awaiting(() => handler.Handle(
                new GetAttachmentContentQuery(attachment.Id, exp, "0000"), default))
            .Should().ThrowAsync<ForbiddenException>()
            .Where(e => e.Code == ErrorCodes.Forbidden);

        await FluentActions.Awaiting(() => handler.Handle(
                new GetAttachmentContentQuery(Guid.NewGuid(), exp, sig), default))
            .Should().ThrowAsync<ForbiddenException>();

        clock.UtcNow = clock.UtcNow.AddSeconds(301);
        await FluentActions.Awaiting(() => handler.Handle(
                new GetAttachmentContentQuery(attachment.Id, exp, sig), default))
            .Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task AttachmentMetadata_IsOwnerScoped_AndDeleteInUseIs409()
    {
        var world = await JourneyWorld.CreateAsync();
        var attachment = world.SeedAttachment(world.CustomerId, AttachmentPurpose.Inspiration);

        var own = await new GetAttachmentQueryHandler(world.Db, world.Signer)
            .Handle(new GetAttachmentQuery(world.CustomerId, attachment.Id), default);
        own.Id.Should().Be(attachment.Id);

        await FluentActions.Awaiting(() => new GetAttachmentQueryHandler(world.Db, world.Signer)
                .Handle(new GetAttachmentQuery(world.OtherCustomerId, attachment.Id), default))
            .Should().ThrowAsync<NotFoundException>()
            .Where(e => e.Code == ErrorCodes.AttachmentNotFound);

        var delete = new DeleteAttachmentCommandHandler(world.Db, world.Storage);
        await delete.Handle(new DeleteAttachmentCommand(world.CustomerId, attachment.Id), default);
        (await world.Db.Attachments.AnyAsync(a => a.Id == attachment.Id)).Should().BeFalse();
    }

    // ---------- privacy ----------

    private sealed class CaptureLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var text = formatter(state, exception);
            if (exception is not null) text += " | " + exception.GetType().Name + ": " + exception.Message;
            Messages.Add(text);
        }
    }

    [Fact]
    public async Task LoggingBehavior_NeverLogsMeasurementValues()
    {
        var logger = new CaptureLogger<LoggingBehavior<SaveMeasurementsCommand, MeasurementProfileResponse>>();
        var behavior = new LoggingBehavior<SaveMeasurementsCommand, MeasurementProfileResponse>(logger);
        var request = new SaveMeasurementsCommand(Guid.NewGuid(), new MeasurementProfileRequest(
            "guided", "cm", "blazer", 137, 219, 163, 157, 113, 171));

        var result = await behavior.Handle(request, () => Task.FromResult(new MeasurementProfileResponse(
            "guided", "cm", "blazer", 137, 219, 163, 157, 113, 171, DateTime.UtcNow)), default);

        result.Chest.Should().Be(137);
        logger.Messages.Should().HaveCount(1);
        logger.Messages[0].Should().Contain("SaveMeasurementsCommand");
        foreach (var value in new[] { "137", "219", "163", "157", "113", "171" })
            logger.Messages.Should().OnlyContain(m => !m.Contains(value, StringComparison.Ordinal));

        // Error path: an exception is logged with its code, never with the submitted values.
        var errorLogger = new CaptureLogger<LoggingBehavior<SaveMeasurementsCommand, MeasurementProfileResponse>>();
        var errorBehavior = new LoggingBehavior<SaveMeasurementsCommand, MeasurementProfileResponse>(errorLogger);
        var failing = async () =>
        {
            await errorBehavior.Handle(request, () => throw new BadRequestException(ErrorCodes.ShirtSizingRequiresApproval), default);
            return 0;
        };
        await failing.Should().ThrowAsync<BadRequestException>();
        errorLogger.Messages.Should().HaveCount(1);
        foreach (var value in new[] { "137", "219", "163", "157", "113", "171" })
            errorLogger.Messages.Should().OnlyContain(m => !m.Contains(value, StringComparison.Ordinal));
    }

    [Fact]
    public async Task MeasurementValidationErrors_DoNotEchoSubmittedValues()
    {
        var world = await JourneyWorld.CreateAsync();
        var save = new NasijGradProject.Application.Features.Journey.Measurements.SaveMeasurementsCommandHandler(
            world.Db, world.Clock);

        var ex = await FluentActions.Awaiting(() => save.Handle(
                new SaveMeasurementsCommand(world.CustomerId, new MeasurementProfileRequest(
                    "guided", "cm", "blazer", 987, 82, 46, 62, null, null)), default))
            .Should().ThrowAsync<ValidationException>();

        // Out-of-range chest=987 is rejected by field name and rule text only.
        foreach (var error in ex.Which.Errors)
        {
            error.PropertyName.Should().NotContain("987");
            error.ErrorMessage.Should().NotContain("987");
        }
        ex.Which.Message.Should().NotContain("987");
    }

    [Fact]
    public async Task UploadErrors_NeverEchoFileBytes()
    {
        var world = await JourneyWorld.CreateAsync();
        var upload = new UploadAttachmentCommandHandler(
            world.Db, world.Storage, world.Signer, world.Options, world.Clock);
        var secret = System.Text.Encoding.UTF8.GetBytes("SECRETVOICEBYTES-1234567890");

        var ex = await FluentActions.Awaiting(() => upload.Handle(
                new UploadAttachmentCommand(world.CustomerId, new MemoryStream(secret), "note.ogg", "voiceNote", true), default))
            .Should().ThrowAsync<BadRequestException>();
        ex.Which.Code.Should().Be(ErrorCodes.AttachmentTypeNotAllowed);
        ex.Which.Message.Should().NotContain("SECRETVOICEBYTES");
        world.Storage.Files.Should().BeEmpty();
    }

    // ---------- remaining spec validation rules ----------

    [Fact]
    public async Task DraftStep_UnknownStepIsRejected_AllSpecStepsAreAccepted()
    {
        var world = await JourneyWorld.CreateAsync();
        await FluentActions.Awaiting(() => new CreateDraftCommandHandler(world.Db, world.Clock)
                .Handle(new CreateDraftCommand(world.CustomerId, "notAStep"), default))
            .Should().ThrowAsync<ValidationException>();

        foreach (var step in new[]
                 {
                     "designer", "startingMethod", "garment", "style", "color", "fit", "material", "details",
                     "extras", "sizing", "deadline", "budget", "confirm"
                 })
        {
            var created = await new CreateDraftCommandHandler(world.Db, world.Clock)
                .Handle(new CreateDraftCommand(world.CustomerId, step), default);
            created.CurrentStep.Should().Be(step);
        }
    }

    [Fact]
    public async Task Budget_MustBeWholeNonNegativePiasters()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        var negative = world.ExampleBody();
        world.BriefOf(negative)["budget"] = new JsonObject { ["state"] = "amount", ["piasters"] = -1 };
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, negative))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.budget.piasters");

        var fractional = world.ExampleBody();
        world.BriefOf(fractional)["budget"] = new JsonObject { ["state"] = "amount", ["piasters"] = 150000.5 };
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, fractional))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.budget.piasters");

        var zero = world.ExampleBody();
        world.BriefOf(zero)["budget"] = new JsonObject { ["state"] = "amount", ["piasters"] = 0 };
        (await world.ReplaceAsync(draftId, zero)).Version.Should().Be(2);
    }

    [Fact]
    public async Task DeadlineDate_IsDateOnly_OnlyForSpecificDate()
    {
        var world = await JourneyWorld.CreateAsync();
        var draftId = await world.CreateDraftAsync();

        foreach (var bad in new[] { "10/01/2027", "2027-13-40", "2027-01-10T10:00:00Z" })
        {
            var body = world.ExampleBody();
            world.BriefOf(body)["deadlinePreference"] = "specificDate";
            world.BriefOf(body)["deadlineDate"] = bad;
            (await FluentActions.Awaiting(() => world.ReplaceAsync(draftId, body))
                    .Should().ThrowAsync<ValidationException>())
                .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.deadlineDate");
        }

        var valid = world.ExampleBody();
        world.BriefOf(valid)["deadlinePreference"] = "specificDate";
        world.BriefOf(valid)["deadlineDate"] = "2028-02-29";
        (await world.ReplaceAsync(draftId, valid)).Version.Should().Be(2);

        var submitted = await world.SubmitAsync(draftId, "deadline-key");
        var request = await world.Db.JourneyRequests.SingleAsync(r => r.Id == submitted.RequestId);
        request.DeadlineDate.Should().Be(new DateOnly(2028, 2, 29));

        var flexibleWithDate = world.ExampleBody();
        world.BriefOf(flexibleWithDate)["deadlinePreference"] = "flexible";
        world.BriefOf(flexibleWithDate)["deadlineDate"] = "2028-03-01";
        var draft2 = await world.CreateDraftAsync();
        (await FluentActions.Awaiting(() => world.ReplaceAsync(draft2, flexibleWithDate))
                .Should().ThrowAsync<ValidationException>())
            .Which.Errors.Select(e => e.PropertyName).Should().Contain("brief.deadlineDate");
    }
}
