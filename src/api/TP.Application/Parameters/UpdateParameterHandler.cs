using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed class UpdateParameterHandler(
    FindTemplateHandler findTemplate, ITemplateRepository repository)
{
    public async Task<TemplateParameter?> HandleAsync(UpdateParameterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var template = await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        var updated = template.UpdateParameter(command.OriginalName, command.Name, command.ParameterType);
        if (updated is null)
        {
            return null;
        }

        await repository.UpdateAsync(template, cancellationToken);
        return updated;
    }
}
