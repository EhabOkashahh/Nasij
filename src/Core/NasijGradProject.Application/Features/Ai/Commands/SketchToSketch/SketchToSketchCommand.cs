using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.SketchToSketch;

public sealed record SketchToSketchCommand(
    string? SpecJson,
    string? Instruction,
    AiFile? FrontFile,
    AiFile? BackFile,
    AiFile? CurrentFrontPng,
    AiFile? CurrentBackPng,
    AiFile? RefImage,
    string? SourceFrontUrl,
    string? SourceBackUrl,
    bool AutoRender,
    string? Views,
    AiFile? Overlay) : IRequest<JsonObject>;
