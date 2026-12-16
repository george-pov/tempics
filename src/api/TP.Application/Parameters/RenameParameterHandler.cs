using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed class RenameParameterHandler(
    FindTemplateHandler findTemplate, IParameterRepository repository)
{
    public async Task<bool> HandleAsync(RenameParameterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var name = TemplateParameter.ParseName(command.NewName);
        ArgumentOutOfRangeException.ThrowIfEqual(command.ParameterId, Guid.Empty);
        await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        return await repository.RenameAsync(
            command.UserId, command.TemplateId, command.ParameterId, name, cancellationToken);
    }
}
