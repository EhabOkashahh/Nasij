using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.ImageToSketch;

public sealed record ImageToSketchCommand(
    AiFile Image,
    AiFile? BackImage,
    AiFile? DetailImage,
    string? Notes,
    bool RemoveBackground,
    string? Prompt,
    string? OutputStyle,
    string? Style,
    string? Mode,
    string? AspectRatio) : IRequest<JsonObject>;
