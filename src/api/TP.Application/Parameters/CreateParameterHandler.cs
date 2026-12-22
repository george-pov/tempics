using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed class CreateParameterHandler(
    FindTemplateHandler findTemplate, ITemplateRepository repository)
{
    public async Task<TemplateParameter> HandleAsync(CreateParameterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var parameter = TemplateParameter.Create(command.Name, command.ParameterType);
        var template = await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        template.AddParameter(parameter);
        await repository.UpdateAsync(template, cancellationToken);
        return parameter;
    }
}
