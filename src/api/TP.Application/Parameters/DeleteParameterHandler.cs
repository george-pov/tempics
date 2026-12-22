using TP.Application.Templates;

namespace TP.Application.Parameters;

public sealed class DeleteParameterHandler(
    FindTemplateHandler findTemplate, ITemplateRepository repository)
{
    public async Task<bool> HandleAsync(DeleteParameterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var template = await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        if (!template.DeleteParameter(command.Name))
        {
            return false;
        }

        await repository.UpdateAsync(template, cancellationToken);
        return true;
    }
}
