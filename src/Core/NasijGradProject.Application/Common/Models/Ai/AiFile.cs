namespace NasijGradProject.Application.Common.Models.Ai;

/// <summary>
/// Transport-agnostic uploaded file. The caller owns and disposes <see cref="Content"/>.
/// </summary>
public sealed record AiFile(Stream Content, string FileName, string ContentType, long Length);
