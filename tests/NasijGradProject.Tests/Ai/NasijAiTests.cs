using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.API.Contracts;
using NasijGradProject.API.Controllers;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Features.Ai.Commands.ExportCadSvg;
using NasijGradProject.Application.Features.Ai.Commands.GeneratePattern;
using NasijGradProject.Application.Features.Ai.Commands.GenerateTechPack;
using NasijGradProject.Application.Features.Ai.Commands.ImageToSketch;
using NasijGradProject.Application.Features.Ai.Commands.RecalculateSize;
using NasijGradProject.Application.Features.Ai.Commands.SketchToSketch;
using NasijGradProject.Application.Features.Ai.Queries.GetMedia;
using NasijGradProject.Application.Features.Ai.Validators;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Infrastructure.AI;
using NSubstitute;

namespace NasijGradProject.Tests.Ai;

public class NasijAiTests
{
    [Fact]
    public async Task ImageToSketch_ForwardsMultipartFields_AndCamelizesResponse()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return Json("""
                {"spec":{},"svg_url":"https://x/a.svg","png_url":"https://x/a.png",
                 "engine_used":"cad","poms":[{"chest_cm":100}],"bom":[]}
                """);
        });

        var result = await client.ImageToSketchAsync(
            new ImageToSketchInput(File("front.png"), null, null, "keep silhouette", true, null, null, null, null, null),
            CancellationToken.None);

        body.Should().Contain("filename=front.png")
            .And.Contain("keep silhouette")
            .And.Contain("remove_background")
            .And.NotContain("back_image");

        result["svgUrl"]!.GetValue<string>().Should().Be("https://x/a.svg");
        result["engineUsed"]!.GetValue<string>().Should().Be("cad");
        result["poms"]![0]!["chestCm"]!.GetValue<int>().Should().Be(100);
    }

    [Fact]
    public async Task ImageToSketch_RewritesOutputUrlsToMediaProxy()
    {
        var client = CreateClient(_ => Task.FromResult(Json("""
            {
              "status":"ok",
              "editorial_flat_url":"/outputs/editorial_front_a1b2.png?t=1",
              "svg_content":"<svg><image href=\"/outputs/x.png\"/></svg>",
              "prompt_used":"/outputs/not-a-link.png"
            }
            """)));

        var result = await client.ImageToSketchAsync(
            new ImageToSketchInput(File("front.png"), null, null, null, false, null, null, null, null, null),
            CancellationToken.None);

        result["editorialFlatUrl"]!.GetValue<string>()
            .Should().Be("/api/v1/ai/media/outputs/editorial_front_a1b2.png?t=1");
        result["svgContent"]!.GetValue<string>().Should().Contain("/outputs/x.png");
        result["promptUsed"]!.GetValue<string>().Should().Be("/outputs/not-a-link.png");
    }

    [Fact]
    public async Task SketchToSketch_SendsSpecJsonAsSnakeCaseText()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok","spec":{},"svg_url":"a","png_url":"b","engine_used":"e"}""");
        });

        await client.SketchToSketchAsync(
            new SketchToSketchInput(
                new GarmentSpec { GarmentCategory = "outerwear", GlobalSize = "XL" },
                "make it oversized",
                null, null, null, null, null, null, null,
                true,
                null, null),
            CancellationToken.None);

        body.Should().Contain("spec_json")
            .And.Contain("garment_category")
            .And.Contain("outerwear")
            .And.Contain("global_size")
            .And.Contain("XL")
            .And.Contain("make it oversized");
    }

    [Fact]
    public async Task SketchToSketch_DirectUpload_OmitsSpecJson()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok"}""");
        });

        await client.SketchToSketchAsync(
            new SketchToSketchInput(
                null, null, File("rough.png"), null, null, null, null, null, null, true, null, null),
            CancellationToken.None);

        body.Should().Contain("name=file")
            .And.NotContain("spec_json")
            .And.Contain("auto_render");
    }

    [Fact]
    public async Task RecalculateSize_WrapsSpecInRequestObject()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok","spec":{},"svg_url":"a","png_url":"b","engine_used":"e"}""");
        });

        await client.RecalculateSizeAsync(
            new RecalculateSizeInput(new GarmentSpec(), "XL", "ALPHA"),
            CancellationToken.None);

        using var document = JsonDocument.Parse(body!);
        var root = document.RootElement;

        root.TryGetProperty("spec", out _).Should().BeTrue();
        root.TryGetProperty("global_size", out var size).Should().BeTrue();
        size.GetString().Should().Be("XL");
        root.TryGetProperty("size_system", out _).Should().BeTrue();
        root.TryGetProperty("garment_category", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Render_SendsGarmentSpecAsRootBody()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok","spec":{},"svg_url":"a","png_url":"b","engine_used":"e"}""");
        });

        await client.RenderAsync(new GarmentSpec { GarmentType = "blazer" }, CancellationToken.None);

        using var document = JsonDocument.Parse(body!);
        var root = document.RootElement;

        root.TryGetProperty("garment_category", out _).Should().BeTrue();
        root.TryGetProperty("garment_type", out var type).Should().BeTrue();
        type.GetString().Should().Be("blazer");
        root.TryGetProperty("spec", out _).Should().BeFalse();
    }

    [Fact]
    public async Task TechPack_SendsSpecEnvelope_ToCanonicalPath()
    {
        string? body = null;
        string? path = null;
        var client = CreateClient(async request =>
        {
            path = request.RequestUri!.AbsolutePath;
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok","bom":[],"poms":[]}""");
        });

        await client.GenerateTechPackAsync(
            new TechPackInput(new GarmentSpec { GarmentType = "shirt" }, "/api/v1/ai/media/outputs/flat.png"),
            CancellationToken.None);

        path.Should().Be("/api/tool2/tech-pack");
        body.Should().Contain("\"spec\"")
            .And.Contain("\"editorial_flat_url\"")
            .And.Contain("/outputs/flat.png");
    }

    [Fact]
    public async Task UpstreamValidationError_MapsToAiValidationException()
    {
        var client = CreateClient(_ => Task.FromResult(Json(
            """{"detail":[{"loc":["body","spec","global_size"],"msg":"invalid size","type":"value_error"}]}""",
            HttpStatusCode.UnprocessableEntity)));

        var exception = await FluentActions
            .Awaiting(() => client.RenderAsync(new GarmentSpec(), CancellationToken.None))
            .Should().ThrowAsync<AiValidationException>();

        exception.Which.Errors.Should().ContainSingle();
        exception.Which.Errors[0].Field.Should().Contain("global_size");
        exception.Which.Errors[0].Message.Should().Be("invalid size");
    }

    [Fact]
    public async Task UpstreamBadRequest_MapsToAiBadRequestException_WithDetail()
    {
        var client = CreateClient(_ => Task.FromResult(Json(
            """{"detail":"Uploaded image file is empty."}""",
            HttpStatusCode.BadRequest)));

        var exception = await FluentActions
            .Awaiting(() => client.RenderAsync(new GarmentSpec(), CancellationToken.None))
            .Should().ThrowAsync<AiBadRequestException>();

        exception.Which.Detail.Should().Be("Uploaded image file is empty.");
    }

    [Fact]
    public async Task UpstreamNotFound_MapsToAiNotFoundException_WithDetail()
    {
        var client = CreateClient(_ => Task.FromResult(Json(
            """{"detail":"Artwork id 'ART-9999' not found."}""",
            HttpStatusCode.NotFound)));

        var exception = await FluentActions
            .Awaiting(() => client.RenderAsync(new GarmentSpec(), CancellationToken.None))
            .Should().ThrowAsync<AiNotFoundException>();

        exception.Which.Detail.Should().Contain("ART-9999");
    }

    [Fact]
    public async Task CancelledSend_WithLiveToken_MapsToAiTimeoutException()
    {
        var client = CreateClient(_ => Task.FromException<HttpResponseMessage>(new OperationCanceledException()));

        await FluentActions
            .Awaiting(() => client.RenderAsync(new GarmentSpec(), CancellationToken.None))
            .Should().ThrowAsync<AiTimeoutException>();
    }

    [Theory]
    [InlineData("/outputs/front.png", "/outputs/front.png")]
    [InlineData("/api/v1/ai/media/outputs/front.png", "/outputs/front.png")]
    [InlineData("https://nasijmain.onrender.com/outputs/front.png", "/outputs/front.png")]
    [InlineData("https://nasij.runasp.net/api/v1/ai/media/outputs/front.png", "/outputs/front.png")]
    [InlineData("https://nasij.runasp.net/api/v1/ai/media/outputs/front.png?v=2", "/outputs/front.png?v=2")]
    [InlineData("data:image/png;base64,AAA", "data:image/png;base64,AAA")]
    [InlineData("https://example.com/logo.png", "https://example.com/logo.png")]
    public void MediaUrl_NormalisesUpstreamAndProxyForms(string input, string expected) =>
        AiMediaUrls.ToUpstream(input).Should().Be(expected);

    [Theory]
    [InlineData("garment_category", "garmentCategory")]
    [InlineData("x_pct", "xPct")]
    [InlineData("poms", "poms")]
    [InlineData("editorial_flat_url", "editorialFlatUrl")]
    [InlineData("XS", "XS")]
    [InlineData("2XL", "2XL")]
    [InlineData("US", "US")]
    public void CasingHelper_ConvertsSnakeCaseToCamelCase(string input, string expected) =>
        AiJsonCasing.ToCamelCase(input).Should().Be(expected);

    [Fact]
    public void CamelizeValues_PreservesMapKeys_AndCamelizesNestedFields()
    {
        var source = JsonNode.Parse("""
            {"linen_slub":{"fabric_gsm":165,"recommended_seam_type":"french_seam"},
             "M":{"chest_cm":100}}
            """)!.AsObject();

        var result = AiJsonCasing.CamelizeValues(source);

        result.ContainsKey("linen_slub").Should().BeTrue();
        result.ContainsKey("M").Should().BeTrue();
        result["linen_slub"]!["fabricGsm"]!.GetValue<int>().Should().Be(165);
        result["linen_slub"]!["recommendedSeamType"]!.GetValue<string>().Should().Be("french_seam");
        result["M"]!["chestCm"]!.GetValue<int>().Should().Be(100);
    }

    [Fact]
    public async Task SizeChart_PreservesSizeKeys_OnTheWire()
    {
        var client = CreateClient(_ => Task.FromResult(Json(
            """{"M":{"us":"8-10","chest_cm":100},"XS":{"us":"2","chest_cm":84}}""")));

        var result = await client.GetSizeChartAsync(CancellationToken.None);

        result.ContainsKey("M").Should().BeTrue();
        result.ContainsKey("XS").Should().BeTrue();
        result["M"]!["chestCm"]!.GetValue<int>().Should().Be(100);
    }

    [Fact]
    public void SnakeCaseSerializer_UsesDocumentedFieldNames()
    {
        var json = AiJson.SerializeToAi(new GarmentSpec());
        json.Should().Contain("\"garment_category\"")
            .And.Contain("\"global_size\"")
            .And.Contain("\"seam_trim\"");

        var artwork = AiJson.SerializeToAi(new ArtworkPlacement { XPct = 10, YPct = 20 });
        artwork.Should().Contain("\"x_pct\"").And.Contain("\"y_pct\"");

        var fabric = AiJson.SerializeToAi(new FabricSpec());
        fabric.Should().Contain("\"fabric_gsm\"").And.Contain("\"fabric_width_cm\"");
    }

    [Fact]
    public void FileValidator_RejectsOversizedAndUnsupportedFiles()
    {
        var validator = new AiFileValidator(new NasijAiOptions { MaxImageBytes = 10 });

        validator.Validate(new AiFile(new MemoryStream(new byte[20]), "a.png", "image/png", 20))
            .IsValid.Should().BeFalse();

        validator.Validate(new AiFile(new MemoryStream(new byte[5]), "a.exe", "application/octet-stream", 5))
            .IsValid.Should().BeFalse();

        validator.Validate(new AiFile(new MemoryStream(new byte[5]), "a.png", "image/png", 5))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public void ArtworkFileValidator_AllowsSvg_OnlyWhenEnabled()
    {
        var strict = new AiFileValidator(new NasijAiOptions());
        var artwork = new AiFileValidator(new NasijAiOptions(), allowSvg: true);

        strict.Validate(new AiFile(new MemoryStream(new byte[5]), "logo.svg", "image/svg+xml", 5))
            .IsValid.Should().BeFalse();

        artwork.Validate(new AiFile(new MemoryStream(new byte[5]), "logo.svg", "image/svg+xml", 5))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ImageToSketchHandler_ForcesRemoveBackgroundFalse_AndForwardsStyleFields()
    {
        var client = Substitute.For<INasijAiClient>();
        client.ImageToSketchAsync(Arg.Any<ImageToSketchInput>(), Arg.Any<CancellationToken>())
            .Returns(new JsonObject());

        var handler = new ImageToSketchCommandHandler(client);
        await handler.Handle(
            new ImageToSketchCommand(
                File("front.png"), null, null, "notes",
                RemoveBackground: true,
                Prompt: "line art only",
                OutputStyle: "line_art",
                Style: "flat",
                Mode: "sketch",
                AspectRatio: "3:2"),
            CancellationToken.None);

        await client.Received(1).ImageToSketchAsync(
            Arg.Is<ImageToSketchInput>(input =>
                input.RemoveBackground == false &&
                input.Prompt == "line art only" &&
                input.OutputStyle == "line_art" &&
                input.Style == "flat" &&
                input.Mode == "sketch" &&
                input.AspectRatio == "3:2"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ImageToSketch_DefaultsOutputStyleAndAspectRatio()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok"}""");
        });

        await client.ImageToSketchAsync(
            new ImageToSketchInput(File("front.png"), null, null, null, true, null, null, null, null, null),
            CancellationToken.None);

        body.Should().Contain("output_style")
            .And.Contain("colored")
            .And.Contain("aspect_ratio")
            .And.Contain("3:2")
            .And.NotContain("name=prompt");
    }

    [Fact]
    public async Task ExportCadSvg_SendsCombinedViewAndOutputStyle()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<svg/>", Encoding.UTF8, "image/svg+xml")
            };
        });

        await client.ExportCadSvgAsync(
            new ExportCadSvgInput(
                "/api/v1/ai/media/outputs/front.png",
                null,
                "/outputs/combined.png",
                null,
                "combined",
                "line_art",
                "style-1"),
            CancellationToken.None);

        body.Should().Contain("front_image_url")
            .And.Contain("/outputs/front.png")
            .And.Contain("image_url")
            .And.Contain("/outputs/combined.png")
            .And.Contain("\"view\":\"combined\"")
            .And.Contain("output_style")
            .And.Contain("line_art");
    }

    [Fact]
    public async Task GeneratePattern_SendsTool3Envelope_ToCanonicalPath()
    {
        string? body = null;
        string? path = null;
        var client = CreateClient(async request =>
        {
            path = request.RequestUri!.AbsolutePath;
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok","svg_url":"/outputs/pattern.svg","dxf_url":"/outputs/pattern.dxf"}""");
        });

        var result = await client.GeneratePatternAsync(
            new GeneratePatternInput(
                new GarmentSpec { GarmentType = "shirt", GlobalSize = "M" },
                "/api/v1/ai/media/outputs/front.png",
                "/outputs/back.png",
                new[] { "S", "M", "L" },
                "M",
                1,
                2.5,
                150,
                true,
                "Oxford shirt"),
            CancellationToken.None);

        path.Should().Be("/api/tool3/generate-pattern");
        body.Should().Contain("\"spec\"")
            .And.Contain("\"garment_type\"")
            .And.Contain("\"front_image_url\"")
            .And.Contain("/outputs/front.png")
            .And.Contain("/outputs/back.png")
            .And.Contain("\"sizes\":[\"S\",\"M\",\"L\"]")
            .And.Contain("\"base_size\":\"M\"")
            .And.Contain("\"seam_allowance_cm\":1")
            .And.Contain("\"hem_allowance_cm\":2.5")
            .And.Contain("\"fabric_width_cm\":150")
            .And.Contain("\"use_ai\":true")
            .And.Contain("\"style_name\":\"Oxford shirt\"");

        result["svgUrl"]!.GetValue<string>().Should().Be("/api/v1/ai/media/outputs/pattern.svg");
        result["dxfUrl"]!.GetValue<string>().Should().Be("/api/v1/ai/media/outputs/pattern.dxf");
    }

    [Fact]
    public async Task GeneratePattern_OmitsOptionalFields_WhenNotSupplied()
    {
        string? body = null;
        var client = CreateClient(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return Json("""{"status":"ok"}""");
        });

        await client.GeneratePatternAsync(
            new GeneratePatternInput(null, null, null, Array.Empty<string>(), "M", 1, 2.5, 150, false, null),
            CancellationToken.None);

        body.Should().NotContain("\"spec\"")
            .And.NotContain("\"sizes\"")
            .And.NotContain("style_name")
            .And.Contain("\"use_ai\":false");
    }

    [Fact]
    public void GeneratePatternValidator_ChecksSizeAndAllowanceBounds()
    {
        var validator = new GeneratePatternCommandValidator();

        validator.Validate(new GeneratePatternCommand(
                null, null, null, Array.Empty<string>(), "M", 1, 2.5, 150, true, null))
            .IsValid.Should().BeTrue();

        validator.Validate(new GeneratePatternCommand(
                null, null, null, Array.Empty<string>(), "  ", 1, 2.5, 150, true, null))
            .IsValid.Should().BeFalse();

        validator.Validate(new GeneratePatternCommand(
                null, null, null, Array.Empty<string>(), "M", 1, 2.5, 0, true, null))
            .IsValid.Should().BeFalse();

        validator.Validate(new GeneratePatternCommand(
                null, null, null, new[] { "M", " " }, "M", 1, 2.5, 150, true, null))
            .IsValid.Should().BeFalse();
    }

    [Fact]
    public void StringList_AcceptsArrayOrCommaSeparatedText()
    {
        AiJsonBody.StringList(JsonSerializer.SerializeToElement(new[] { "S", "M", " L " }))
            .Should().Equal("S", "M", "L");

        AiJsonBody.StringList(JsonSerializer.SerializeToElement("S, M ,L"))
            .Should().Equal("S", "M", "L");

        AiJsonBody.StringList(null).Should().BeEmpty();
    }

    [Fact]
    public void GeneratePatternRequest_AcceptsSnakeCaseAliases_AndDocumentedDefaults()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var snake = JsonSerializer.Deserialize<GeneratePatternRequest>("""
            {
              "spec": { "garment_type": "shirt" },
              "front_image_url": "/outputs/front.png",
              "back_image_url": "/outputs/back.png",
              "sizes": ["S", "M"],
              "base_size": "L",
              "seam_allowance_cm": "1.5",
              "hem_allowance_cm": 3,
              "fabric_width_cm": 140,
              "use_ai": false,
              "style_name": "Oxford shirt"
            }
            """, options)!;

        snake.ResolveSpec().Should().Contain("garment_type");
        snake.ResolveFrontImageUrl().Should().Be("/outputs/front.png");
        snake.ResolveBackImageUrl().Should().Be("/outputs/back.png");
        snake.ResolveSizes().Should().Equal("S", "M");
        snake.ResolveBaseSize().Should().Be("L");
        snake.ResolveSeamAllowanceCm().Should().Be(1.5);
        snake.ResolveHemAllowanceCm().Should().Be(3);
        snake.ResolveFabricWidthCm().Should().Be(140);
        snake.ResolveUseAi().Should().BeFalse();
        snake.ResolveStyleName().Should().Be("Oxford shirt");

        var camel = JsonSerializer.Deserialize<GeneratePatternRequest>("""
            { "frontImageUrl": "/outputs/front.png", "sizes": "S,M", "baseSize": "M" }
            """, options)!;

        camel.ResolveFrontImageUrl().Should().Be("/outputs/front.png");
        camel.ResolveSizes().Should().Equal("S", "M");

        var empty = JsonSerializer.Deserialize<GeneratePatternRequest>("{}", options)!;
        empty.ResolveSpec().Should().BeNull();
        empty.ResolveSizes().Should().BeEmpty();
        empty.ResolveBaseSize().Should().Be("M");
        empty.ResolveSeamAllowanceCm().Should().Be(1);
        empty.ResolveHemAllowanceCm().Should().Be(2.5);
        empty.ResolveFabricWidthCm().Should().Be(150);
        empty.ResolveUseAi().Should().BeTrue();
    }

    [Fact]
    public void ExportCadSvgValidator_ChecksViewAndImageRequirement()
    {
        var validator = new ExportCadSvgCommandValidator();

        validator.Validate(new ExportCadSvgCommand(null, null, null, null, "combined", null, null))
            .IsValid.Should().BeFalse();

        validator.Validate(new ExportCadSvgCommand(
                "/outputs/f.png", "/outputs/b.png", null, null, "combined", "auto", null))
            .IsValid.Should().BeTrue();

        validator.Validate(new ExportCadSvgCommand(null, null, "/outputs/both.png", null, "combined", null, null))
            .IsValid.Should().BeTrue();

        validator.Validate(new ExportCadSvgCommand(null, null, null, null, "side", null, null))
            .IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("colored", true)]
    [InlineData("line_art", true)]
    [InlineData("watercolour", false)]
    public void ImageToSketchValidator_ChecksOutputStyle(string outputStyle, bool expected)
    {
        var validator = new ImageToSketchCommandValidator(new NasijAiOptions());
        var command = new ImageToSketchCommand(
            File("front.png"), null, null, null, true, null, outputStyle, null, null, null);

        validator.Validate(command).IsValid.Should().Be(expected);
    }

    [Theory]
    [InlineData("front", true)]
    [InlineData("front_and_back", true)]
    [InlineData("side", false)]
    public void SketchToSketchValidator_ChecksViews(string views, bool expected)
    {
        var validator = new SketchToSketchCommandValidator(new NasijAiOptions());
        var command = new SketchToSketchCommand(
            """{"garmentType":"shirt"}""", "edit", null, null, null, null, null,
            null, null, true, views, null);

        validator.Validate(command).IsValid.Should().Be(expected);
    }

    [Fact]
    public async Task SketchToSketchHandler_RejectsInvalidSpecJson()
    {
        var handler = new SketchToSketchCommandHandler(Substitute.For<INasijAiClient>());

        await FluentActions
            .Awaiting(() => handler.Handle(
                new SketchToSketchCommand("{not valid json", "edit", null, null, null, null, null, null, null, true, null, null),
                CancellationToken.None))
            .Should().ThrowAsync<ValidationException>();
    }

    private const string ImageToSketchEnvelope = """
        {
          "status": "ok",
          "spec": {
            "garmentCategory": "top",
            "garmentType": "hoodie",
            "sizeSystem": "ALPHA",
            "globalSize": "M",
            "chestCm": 110.0
          },
          "garmentSpec": { "garmentCategory": "top", "garmentType": "shirt" },
          "primarySpec": { "garmentCategory": "top", "garmentType": "shirt" },
          "svgUrl": "/outputs/sketch_latest.svg",
          "poms": []
        }
        """;

    [Fact]
    public void TryParseSpec_ExtractsNestedSpecFromImageToSketchEnvelope()
    {
        AiJson.TryParseSpec(ImageToSketchEnvelope, out var spec, out var error).Should().BeTrue();
        error.Should().BeNull();
        spec!.GarmentType.Should().Be("hoodie");
        spec.GlobalSize.Should().Be("M");
        spec.ChestCm.Should().Be(110.0);
    }

    [Fact]
    public void TryParseSpec_AcceptsBareCamelCaseSpec()
    {
        const string json =
            """{"garmentCategory":"top","garmentType":"hoodie","globalSize":"XL"}""";

        AiJson.TryParseSpec(json, out var spec, out _).Should().BeTrue();
        spec!.GarmentType.Should().Be("hoodie");
        spec.GlobalSize.Should().Be("XL");
    }

    [Fact]
    public void TryParseSpec_AcceptsBareSnakeCaseSpec()
    {
        const string json =
            """{"garment_category":"top","garment_type":"hoodie","global_size":"XL"}""";

        AiJson.TryParseSpec(json, out var spec, out _).Should().BeTrue();
        spec!.GarmentType.Should().Be("hoodie");
        spec.GlobalSize.Should().Be("XL");
    }

    [Fact]
    public void TryParseSpec_RejectsEnvelopeWithoutNestedSpec()
    {
        const string json = """{"status":"ok","svgUrl":"/outputs/x.svg","poms":[]}""";

        AiJson.TryParseSpec(json, out _, out var error).Should().BeFalse();
        error.Should().Contain("'spec' object");
    }

    [Fact]
    public async Task SketchToSketchHandler_UsesSpecFromImageToSketchEnvelope()
    {
        var client = Substitute.For<INasijAiClient>();
        client.SketchToSketchAsync(Arg.Any<SketchToSketchInput>(), Arg.Any<CancellationToken>())
            .Returns(new JsonObject());

        var handler = new SketchToSketchCommandHandler(client);
        await handler.Handle(
            new SketchToSketchCommand(ImageToSketchEnvelope, "make it crewneck", null, null, null, null, null, null, null, true, null, null),
            CancellationToken.None);

        await client.Received(1).SketchToSketchAsync(
            Arg.Is<SketchToSketchInput>(input =>
                input.Spec != null &&
                input.Spec.GarmentType == "hoodie" &&
                input.Spec.GlobalSize == "M"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SketchToSketchValidator_RequiresSpec_WhenNotDirectUpload()
    {
        var validator = new SketchToSketchCommandValidator(new NasijAiOptions());

        var result = await validator.ValidateAsync(
            new SketchToSketchCommand("   ", "make it crewneck", null, null, null, null, null, null, null, true, null, null));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.ErrorMessage.Contains("'spec' field"));
    }

    [Fact]
    public async Task SketchToSketchValidator_AllowsDirectUpload_WithoutSpecOrInstruction()
    {
        var validator = new SketchToSketchCommandValidator(new NasijAiOptions());

        var result = await validator.ValidateAsync(
            new SketchToSketchCommand(null, null, File("rough.png"), null, null, null, null, null, null, true, null, null));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void SketchToSketchForm_ResolvesSpecAndAliases()
    {
        new SketchToSketchForm { Spec = """{"a":1}""" }.ResolveSpec().Should().Be("""{"a":1}""");
        new SketchToSketchForm { SpecJson = """{"b":2}""" }.ResolveSpec().Should().Be("""{"b":2}""");
        new SketchToSketchForm { SpecJsonSnake = """{"c":3}""" }.ResolveSpec().Should().Be("""{"c":3}""");
        new SketchToSketchForm { GarmentSpecSnake = """{"d":4}""" }.ResolveSpec().Should().Be("""{"d":4}""");

        new SketchToSketchForm
        {
            Spec = " ",
            SpecJson = """{"b":2}""",
            SpecJsonSnake = """{"c":3}"""
        }.ResolveSpec().Should().Be("""{"b":2}""");

        new SketchToSketchForm().ResolveSpec().Should().BeEmpty();
        new SketchToSketchForm { EditPrompt = "make it red" }.ResolveInstruction().Should().Be("make it red");
        new SketchToSketchForm { SourceFrontUrlSnake = "/outputs/a.png" }
            .ResolveSourceFrontUrl().Should().Be("/outputs/a.png");
        new SketchToSketchForm { AutoRenderSnake = false }.ResolveAutoRender().Should().BeFalse();
        new SketchToSketchForm().ResolveAutoRender().Should().BeTrue();
    }

    [Fact]
    public async Task RecalculateSizeHandler_NormalizesSizeValues()
    {
        var client = Substitute.For<INasijAiClient>();
        client.RecalculateSizeAsync(Arg.Any<RecalculateSizeInput>(), Arg.Any<CancellationToken>())
            .Returns(new JsonObject());

        var handler = new RecalculateSizeCommandHandler(client);
        await handler.Handle(new RecalculateSizeCommand(new GarmentSpec(), " xl ", "alpha"), CancellationToken.None);

        await client.Received(1).RecalculateSizeAsync(
            Arg.Is<RecalculateSizeInput>(input => input.GlobalSize == "XL" && input.SizeSystem == "ALPHA"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MediaHandler_RejectsPathsOutsideOutputs()
    {
        var client = Substitute.For<INasijAiClient>();
        var handler = new GetMediaQueryHandler(client);

        await FluentActions
            .Awaiting(() => handler.Handle(new GetMediaQuery("secrets/appsettings.json", null), CancellationToken.None))
            .Should().ThrowAsync<AiBadRequestException>();

        await client.DidNotReceiveWithAnyArgs()
            .GetMediaAsync(default!, default, default);
    }

    [Fact]
    public async Task MediaHandler_ReturnsAllowlistedContent()
    {
        var client = Substitute.For<INasijAiClient>();
        client.GetMediaAsync("outputs/a.png", "t=1", Arg.Any<CancellationToken>())
            .Returns(new AiMediaContent(new byte[] { 1, 2, 3 }, "image/png"));

        var handler = new GetMediaQueryHandler(client);
        var result = await handler.Handle(new GetMediaQuery("outputs/a.png", "t=1"), CancellationToken.None);

        result.ContentType.Should().Be("image/png");
        result.Content.Should().HaveCount(3);
    }

    [Fact]
    public void MediaProxy_IsPublic_WhileAiToolsRequireDesigner()
    {
        typeof(AiMediaController)
            .GetCustomAttributes(typeof(AllowAnonymousAttribute), true)
            .Should().NotBeEmpty();

        foreach (var controller in new[] { typeof(AiController), typeof(AiCatalogController) })
        {
            controller
                .GetCustomAttributes(typeof(AuthorizeAttribute), true)
                .Cast<AuthorizeAttribute>()
                .Should().Contain(attribute => attribute.Policy == "DesignerOnly");
        }
    }

    private static NasijAiClient CreateClient(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> responder,
        NasijAiOptions? options = null)
    {
        var http = new HttpClient(new StubHandler(responder))
        {
            BaseAddress = new Uri("https://ai.test/"),
            Timeout = Timeout.InfiniteTimeSpan
        };

        return new NasijAiClient(http, options ?? new NasijAiOptions(), NullLogger<NasijAiClient>.Instance);
    }

    private static AiFile File(string name) =>
        new(new MemoryStream(new byte[] { 1, 2, 3 }), name, "image/png", 3);

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => responder(request);
    }
}
