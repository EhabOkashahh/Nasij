using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.UploadArtwork;

public sealed record UploadArtworkCommand(
    AiFile Image,
    string? Name,
    string? Zone,
    string? Technique,
    double? WidthCm,
    double? HeightCm,
    double? OffsetFromNeckCm,
    int? ColorCount,
    bool? RemoveBg) : IRequest<JsonObject>;
