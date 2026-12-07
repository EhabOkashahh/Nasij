using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Queries.DownloadMedia;

public sealed record AiDownload(byte[] Content, string ContentType, string FileName);

public sealed record DownloadMediaQuery(string Path, string? Query) : IRequest<AiDownload>;
