using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.MashupToSketch;

public sealed record MashupToSketchCommand(
    IReadOnlyList<AiFile> Images,
    string? DesignBrief) : IRequest<JsonObject>;
