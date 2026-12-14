using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Infrastructure.AI;

public sealed class NasijAiClient(
    HttpClient http,
    NasijAiOptions options,
    ILogger<NasijAiClient> logger) : INasijAiClient
{
    private const string ImageToSketchPath = "/api/tool1/image-to-sketch";
    private const string RenderBottomPath = "/api/tool1/render-bottom";
    private const string MashupToSketchPath = "/api/tool1/mashup-to-sketch";
    private const string SketchToSketchPath = "/api/tool2/sketch-to-sketch";
    private const string RecalculateSizePath = "/api/spec/recalculate-size";
    private const string RenderPath = "/api/render";
    private const string ExportCadSvgPath = "/api/export-cad-svg";
    private const string EditorialFlatPath = "/api/tool2/editorial-flat";
    private const string TechPackPath = "/api/tool2/tech-pack";
    private const string FabricEstimatePath = "/api/fabric/estimate";
    private const string UploadArtworkPath = "/api/tool2/upload-artwork";
    private const string UpdateArtworkPositionPath = "/api/tool2/update-artwork-position";
    private const string GeneratePatternPath = "/api/tool3/generate-pattern";
    private const string SizeChartPath = "/api/size-chart";
    private const string FabricPresetsPath = "/api/fabric-presets";

    public async Task<JsonObject> ImageToSketchAsync(ImageToSketchInput input, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        AddFile(form, "image", input.Image);
        if (input.BackImage is not null)
            AddFile(form, "back_image", input.BackImage);
        if (input.DetailImage is not null)
            AddFile(form, "detail_image", input.DetailImage);

        form.Add(new StringContent(input.Notes ?? string.Empty, Encoding.UTF8), "notes");

        if (!string.IsNullOrWhiteSpace(input.Prompt))
            form.Add(new StringContent(input.Prompt, Encoding.UTF8), "prompt");

        form.Add(
            new StringContent(DefaultIfEmpty(input.OutputStyle, "colored"), Encoding.UTF8),
            "output_style");

        if (!string.IsNullOrWhiteSpace(input.Style))
            form.Add(new StringContent(input.Style, Encoding.UTF8), "style");

        if (!string.IsNullOrWhiteSpace(input.Mode))
            form.Add(new StringContent(input.Mode, Encoding.UTF8), "mode");

        form.Add(
            new StringContent(DefaultIfEmpty(input.AspectRatio, "3:2"), Encoding.UTF8),
            "aspect_ratio");

        form.Add(new StringContent(input.RemoveBackground ? "true" : "false"), "remove_background");

        using var request = new HttpRequestMessage(HttpMethod.Post, ImageToSketchPath) { Content = form };
        ApplyAuth(request);

        using var response = await SendAsync(request, ImageToSketchPath, options.ImageTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> SketchToSketchAsync(SketchToSketchInput input, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();

        if (input.Spec is not null)
            form.Add(new StringContent(AiJson.SerializeToAi(input.Spec), Encoding.UTF8), "spec_json");

        if (!string.IsNullOrWhiteSpace(input.Instruction))
            form.Add(new StringContent(input.Instruction, Encoding.UTF8), "instruction");

        form.Add(new StringContent(input.AutoRender ? "true" : "false"), "auto_render");

        if (!string.IsNullOrWhiteSpace(input.Views))
            form.Add(new StringContent(input.Views, Encoding.UTF8), "views");

        if (input.Overlay is not null)
            AddFile(form, "overlay", input.Overlay);

        if (input.FrontFile is not null)
            AddFile(form, "file", input.FrontFile);
        if (input.BackFile is not null)
            AddFile(form, "back_file", input.BackFile);
        if (input.CurrentFrontPng is not null)
            AddFile(form, "current_front_png", input.CurrentFrontPng);
        if (input.CurrentBackPng is not null)
            AddFile(form, "current_back_png", input.CurrentBackPng);
        if (input.RefImage is not null)
            AddFile(form, "ref_image", input.RefImage);

        var sourceFront = AiMediaUrls.ToUpstream(input.SourceFrontUrl);
        if (!string.IsNullOrWhiteSpace(sourceFront))
            form.Add(new StringContent(sourceFront, Encoding.UTF8), "source_front_url");

        var sourceBack = AiMediaUrls.ToUpstream(input.SourceBackUrl);
        if (!string.IsNullOrWhiteSpace(sourceBack))
            form.Add(new StringContent(sourceBack, Encoding.UTF8), "source_back_url");

        using var request = new HttpRequestMessage(HttpMethod.Post, SketchToSketchPath) { Content = form };
        ApplyAuth(request);

        using var response = await SendAsync(request, SketchToSketchPath, options.ImageTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> RecalculateSizeAsync(RecalculateSizeInput input, CancellationToken cancellationToken)
    {
        var body = new RecalculateSizeRequest
        {
            Spec = input.Spec,
            GlobalSize = input.GlobalSize,
            SizeSystem = input.SizeSystem
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, RecalculateSizePath)
        {
            Content = JsonContent.Create(body, options: AiJson.SnakeCase)
        };
        ApplyAuth(request);

        using var response = await SendAsync(request, RecalculateSizePath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> RenderAsync(GarmentSpec spec, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, RenderPath)
        {
            Content = JsonContent.Create(spec, options: AiJson.SnakeCase)
        };
        ApplyAuth(request);

        using var response = await SendAsync(request, RenderPath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> GenerateTechPackAsync(TechPackInput input, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["spec"] = AiJson.ToAiNode(input.Spec),
            ["editorial_flat_url"] = AiMediaUrls.ToUpstream(input.EditorialFlatUrl)
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, TechPackPath)
        {
            Content = JsonBody(body)
        };
        ApplyAuth(request);

        using var response = await SendAsync(request, TechPackPath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> EstimateFabricAsync(GarmentSpec spec, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, FabricEstimatePath)
        {
            Content = JsonContent.Create(spec, options: AiJson.SnakeCase)
        };
        ApplyAuth(request);

        using var response = await SendAsync(request, FabricEstimatePath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> RenderBottomAsync(RenderBottomInput input, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        form.Add(
            new StringContent(AiJson.SerializeToAi(input.BottomSpec), Encoding.UTF8),
            "bottom_spec_json");

        if (input.Image is not null)
            AddFile(form, "image", input.Image);

        if (!string.IsNullOrWhiteSpace(input.Notes))
            form.Add(new StringContent(input.Notes, Encoding.UTF8), "notes");

        using var request = new HttpRequestMessage(HttpMethod.Post, RenderBottomPath) { Content = form };
        ApplyAuth(request);

        using var response = await SendAsync(request, RenderBottomPath, options.ImageTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> MashupToSketchAsync(MashupToSketchInput input, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        foreach (var image in input.Images)
            AddFile(form, "images", image);

        if (!string.IsNullOrWhiteSpace(input.DesignBrief))
            form.Add(new StringContent(input.DesignBrief, Encoding.UTF8), "design_brief");

        using var request = new HttpRequestMessage(HttpMethod.Post, MashupToSketchPath) { Content = form };
        ApplyAuth(request);

        using var response = await SendAsync(request, MashupToSketchPath, options.ImageTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<AiBinaryResponse> ExportCadSvgAsync(ExportCadSvgInput input, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["front_image_url"] = AiMediaUrls.ToUpstream(input.FrontImageUrl),
            ["back_image_url"] = AiMediaUrls.ToUpstream(input.BackImageUrl),
            ["image_url"] = AiMediaUrls.ToUpstream(input.ImageUrl),
            ["combined_image_url"] = AiMediaUrls.ToUpstream(input.CombinedImageUrl),
            ["view"] = input.View,
            ["output_style"] = DefaultIfEmpty(input.OutputStyle, "auto"),
            ["job_id"] = input.JobId
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, ExportCadSvgPath)
        {
            Content = JsonBody(body)
        };
        ApplyAuth(request);

        using var response = await SendAsync(request, ExportCadSvgPath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadBinaryAsync(response, cancellationToken);
    }

    public async Task<JsonObject> EditorialFlatAsync(EditorialFlatInput input, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["spec"] = AiJson.ToAiNode(input.Spec),
            ["instruction"] = input.Instruction,
            ["base_image_url"] = AiMediaUrls.ToUpstream(input.BaseImageUrl)
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, EditorialFlatPath)
        {
            Content = JsonBody(body)
        };
        ApplyAuth(request);

        using var response = await SendAsync(request, EditorialFlatPath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> UploadArtworkAsync(UploadArtworkInput input, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        AddFile(form, "image", input.Image);

        if (!string.IsNullOrWhiteSpace(input.Name))
            form.Add(new StringContent(input.Name, Encoding.UTF8), "name");
        if (!string.IsNullOrWhiteSpace(input.Zone))
            form.Add(new StringContent(input.Zone, Encoding.UTF8), "zone");
        if (!string.IsNullOrWhiteSpace(input.Technique))
            form.Add(new StringContent(input.Technique, Encoding.UTF8), "technique");
        if (input.WidthCm.HasValue)
            form.Add(new StringContent(FormatNumber(input.WidthCm.Value)), "width_cm");
        if (input.HeightCm.HasValue)
            form.Add(new StringContent(FormatNumber(input.HeightCm.Value)), "height_cm");
        if (input.OffsetFromNeckCm.HasValue)
            form.Add(new StringContent(FormatNumber(input.OffsetFromNeckCm.Value)), "offset_from_neck_cm");
        if (input.ColorCount.HasValue)
            form.Add(new StringContent(input.ColorCount.Value.ToString()), "color_count");
        if (input.RemoveBg.HasValue)
            form.Add(new StringContent(input.RemoveBg.Value ? "true" : "false"), "remove_bg");

        using var request = new HttpRequestMessage(HttpMethod.Post, UploadArtworkPath) { Content = form };
        ApplyAuth(request);

        using var response = await SendAsync(request, UploadArtworkPath, options.ImageTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> UpdateArtworkPositionAsync(
        UpdateArtworkPositionInput input,
        CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["spec"] = AiJson.ToAiNode(input.Spec),
            ["artwork_id"] = input.ArtworkId,
            ["x_pct"] = input.XPct,
            ["y_pct"] = input.YPct
        };

        if (input.WidthCm.HasValue)
            body["width_cm"] = input.WidthCm.Value;
        if (input.HeightCm.HasValue)
            body["height_cm"] = input.HeightCm.Value;
        if (input.OffsetFromNeckCm.HasValue)
            body["offset_from_neck_cm"] = input.OffsetFromNeckCm.Value;

        using var request = new HttpRequestMessage(HttpMethod.Post, UpdateArtworkPositionPath)
        {
            Content = JsonBody(body)
        };
        ApplyAuth(request);

        using var response = await SendAsync(
            request,
            UpdateArtworkPositionPath,
            options.GenerationTimeoutSeconds,
            cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> GeneratePatternAsync(
        GeneratePatternInput input,
        CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["front_image_url"] = AiMediaUrls.ToUpstream(input.FrontImageUrl),
            ["back_image_url"] = AiMediaUrls.ToUpstream(input.BackImageUrl),
            ["base_size"] = input.BaseSize,
            ["seam_allowance_cm"] = input.SeamAllowanceCm,
            ["hem_allowance_cm"] = input.HemAllowanceCm,
            ["fabric_width_cm"] = input.FabricWidthCm,
            ["use_ai"] = input.UseAi
        };

        if (input.Spec is not null)
            body["spec"] = AiJson.ToAiNode(input.Spec);

        if (input.Sizes.Count > 0)
        {
            var sizes = new JsonArray();
            foreach (var size in input.Sizes)
                sizes.Add(size);

            body["sizes"] = sizes;
        }

        if (!string.IsNullOrWhiteSpace(input.StyleName))
            body["style_name"] = input.StyleName;

        using var request = new HttpRequestMessage(HttpMethod.Post, GeneratePatternPath)
        {
            Content = JsonBody(body)
        };
        ApplyAuth(request);

        using var response = await SendAsync(
            request,
            GeneratePatternPath,
            options.GenerationTimeoutSeconds,
            cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    public async Task<JsonObject> GetSizeChartAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, SizeChartPath);
        ApplyAuth(request);

        using var response = await SendAsync(request, SizeChartPath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken, preserveTopLevelKeys: true);
    }

    public async Task<JsonObject> GetFabricPresetsAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, FabricPresetsPath);
        ApplyAuth(request);

        using var response = await SendAsync(request, FabricPresetsPath, options.GenerationTimeoutSeconds, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken, preserveTopLevelKeys: true);
    }

    public async Task<AiMediaContent> GetMediaAsync(string path, string? query, CancellationToken cancellationToken)
    {
        var target = "/" + path.TrimStart('/');
        if (!string.IsNullOrWhiteSpace(query))
            target += "?" + query.TrimStart('?');

        using var request = new HttpRequestMessage(HttpMethod.Get, target);
        ApplyAuth(request);

        using var response = await SendAsync(request, target, options.GenerationTimeoutSeconds, cancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";

        return new AiMediaContent(bytes, contentType);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        string path,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var response = await http.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                timeout.Token);
            stopwatch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                Exception failure;
                try
                {
                    failure = await ReadFailureAsync(response, path, cancellationToken);
                }
                finally
                {
                    response.Dispose();
                }

                throw failure;
            }

            logger.LogInformation(
                "AI call {Method} {Path} returned {StatusCode} in {ElapsedMs}ms",
                request.Method.Method,
                path,
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds);

            return response;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("AI call {Method} {Path} timed out after {TimeoutSeconds}s", request.Method.Method, path, timeoutSeconds);
            throw new AiTimeoutException();
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "AI call {Method} {Path} could not reach the service", request.Method.Method, path);
            throw new AiServiceUnavailableException(ex.Message);
        }
    }

    private async Task<Exception> ReadFailureAsync(
        HttpResponseMessage response,
        string path,
        CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        var body = string.Empty;

        try
        {
            body = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception)
        {
            // The status code is enough; keep the original error path.
        }

        logger.LogWarning(
            "AI call {Method} {Path} returned {StatusCode}: {Body}",
            response.RequestMessage?.Method.Method ?? "POST",
            path,
            status,
            Truncate(body));

        var detail = ExtractDetail(body);

        if (status == (int)HttpStatusCode.BadRequest)
            return new AiBadRequestException(detail);

        if (status == (int)HttpStatusCode.NotFound)
            return new AiNotFoundException(detail);

        if (status == (int)HttpStatusCode.UnprocessableEntity)
            return new AiValidationException(ParseValidationErrors(body));

        if (status == (int)HttpStatusCode.TooManyRequests)
            return new TooManyRequestsException(ErrorCodes.TooManyRequests);

        return new AiServiceUnavailableException(detail ?? $"upstream returned {status}");
    }

    private static async Task<JsonObject> ReadJsonAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken,
        bool preserveTopLevelKeys = false)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
            return new JsonObject();

        var node = JsonNode.Parse(body);
        if (node is not JsonObject obj)
            return new JsonObject { ["data"] = node };

        var camel = preserveTopLevelKeys
            ? AiJsonCasing.CamelizeValues(obj)
            : AiJsonCasing.ToCamelCase(obj);

        return AiMediaUrls.RewriteForFrontend(camel);
    }

    private static async Task<AiBinaryResponse> ReadBinaryAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";

        var disposition = response.Content.Headers.ContentDisposition;
        var fileName = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"');

        var cacheStatus = response.Headers.TryGetValues("X-CAD-Cache", out var cache)
            ? cache.FirstOrDefault()
            : null;

        return new AiBinaryResponse(bytes, contentType, fileName, cacheStatus);
    }

    private void ApplyAuth(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(options.ApiKey))
            request.Headers.TryAddWithoutValidation(options.ApiKeyHeader, options.ApiKey);
    }

    private static HttpContent JsonBody(JsonObject body) =>
        new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

    private static void AddFile(MultipartFormDataContent form, string field, AiFile file)
    {
        var content = new StreamContent(file.Content);
        content.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);

        form.Add(content, field, file.FileName);
    }

    private static string DefaultIfEmpty(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;

    private static string FormatNumber(double value) =>
        value.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture);

    private static string? ExtractDetail(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("detail", out var detail))
                return null;

            if (detail.ValueKind == JsonValueKind.String)
                return detail.GetString();

            if (detail.ValueKind == JsonValueKind.Array)
            {
                var messages = detail.EnumerateArray()
                    .Select(item => item.ValueKind == JsonValueKind.Object &&
                                    item.TryGetProperty("msg", out var msg)
                        ? msg.GetString()
                        : item.ToString())
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .ToArray();

                return messages.Length == 0 ? null : string.Join("; ", messages);
            }
        }
        catch (JsonException)
        {
            return Truncate(body);
        }

        return null;
    }

    private static IReadOnlyList<AiValidationError> ParseValidationErrors(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("detail", out var detail) &&
                detail.ValueKind == JsonValueKind.Array)
            {
                var errors = new List<AiValidationError>();

                foreach (var item in detail.EnumerateArray())
                {
                    var message = item.TryGetProperty("msg", out var msg)
                        ? msg.GetString() ?? "Invalid value"
                        : "Invalid value";

                    var field = "request";
                    if (item.TryGetProperty("loc", out var loc) && loc.ValueKind == JsonValueKind.Array)
                    {
                        field = string.Join(
                            ".",
                            loc.EnumerateArray()
                                .Select(part => part.ToString())
                                .Where(part => !string.IsNullOrEmpty(part)));
                    }

                    errors.Add(new AiValidationError(field, message));
                }

                if (errors.Count > 0)
                    return errors;
            }
        }
        catch (JsonException)
        {
            // Fall through to the generic error.
        }

        return new[] { new AiValidationError("request", "The design service rejected the request.") };
    }

    private static string Truncate(string value) =>
        value.Length <= 2000 ? value : value[..2000] + "...";
}
