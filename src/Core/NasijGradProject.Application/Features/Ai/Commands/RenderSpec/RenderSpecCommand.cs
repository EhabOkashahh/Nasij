using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.RenderSpec;

public sealed record RenderSpecCommand(GarmentSpec Spec) : IRequest<JsonObject>;
