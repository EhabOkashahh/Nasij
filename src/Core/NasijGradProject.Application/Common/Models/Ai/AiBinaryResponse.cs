namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>A binary pass-through response (for example the CAD SVG exporter).</summary>
public sealed record AiBinaryResponse(
    byte[] Content,
    string ContentType,
    string? FileName,
    string? CacheStatus);

/// <summary>Streamed upstream asset fetched through the Designer-only media proxy.</summary>
public sealed record AiMediaContent(
    byte[] Content,
    string ContentType);
