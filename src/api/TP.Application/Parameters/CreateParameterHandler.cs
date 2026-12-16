using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed class CreateParameterHandler(
    FindTemplateHandler findTemplate, IParameterRepository repository)
{
    public async Task<TemplateParameter> HandleAsync(CreateParameterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var parameter = TemplateParameter.Create(Guid.NewGuid(), command.Name, command.ParameterType);
        await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        await repository.CreateAsync(command.UserId, command.TemplateId, parameter, cancellationToken);
        return parameter;
    }
}
