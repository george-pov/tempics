using TP.Application.Templates;

namespace TP.Application.Parameters;

public sealed class DeleteParameterHandler(
    FindTemplateHandler findTemplate, IParameterRepository repository)
{
    public async Task<bool> HandleAsync(DeleteParameterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        return await repository.DeleteAsync(command.UserId, command.TemplateId, command.ParameterId, cancellationToken);
    }
}
