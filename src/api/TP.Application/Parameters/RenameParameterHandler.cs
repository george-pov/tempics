using TP.Application.Templates;

namespace TP.Application.Parameters;

public sealed class RenameParameterHandler(
    FindTemplateHandler findTemplate, IParameterRepository repository)
{
    public async Task<bool> HandleAsync(RenameParameterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfEqual(command.ParameterId, Guid.Empty);
        await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        var snapshot = await repository.GetAsync(command.UserId, command.TemplateId, cancellationToken);
        var parameter = snapshot.Parameters.Rename(command.ParameterId, command.NewName);
        if (parameter is null)
        {
            return false;
        }

        return await repository.RenameAsync(
            command.UserId, command.TemplateId, parameter, snapshot.Version, cancellationToken);
    }
}
