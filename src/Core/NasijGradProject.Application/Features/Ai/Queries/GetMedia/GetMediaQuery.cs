using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Queries.GetMedia;

public sealed record GetMediaQuery(string Path, string? Query) : IRequest<AiMediaContent>;
