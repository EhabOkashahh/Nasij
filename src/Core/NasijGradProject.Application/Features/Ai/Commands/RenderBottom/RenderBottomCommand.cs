using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.RenderBottom;

public sealed record RenderBottomCommand(
    string BottomSpecJson,
    AiFile? Image,
    string? Notes) : IRequest<JsonObject>;
