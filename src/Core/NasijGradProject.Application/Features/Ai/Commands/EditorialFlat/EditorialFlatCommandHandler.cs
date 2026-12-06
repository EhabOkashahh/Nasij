using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.EditorialFlat;

public sealed class EditorialFlatCommandHandler(INasijAiClient client)
    : IRequestHandler<EditorialFlatCommand, JsonObject>
{
    public Task<JsonObject> Handle(EditorialFlatCommand request, CancellationToken cancellationToken) =>
        client.EditorialFlatAsync(
            new EditorialFlatInput(request.Spec, request.Instruction, request.BaseImageUrl),
            cancellationToken);
}
