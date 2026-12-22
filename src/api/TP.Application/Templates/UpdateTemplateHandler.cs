namespace TP.Application.Templates;

public sealed class UpdateTemplateHandler(
    FindTemplateHandler findTemplate, ITemplateRepository repository)
{
    public async Task HandleAsync(
        UpdateTemplateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        cancellationToken.ThrowIfCancellationRequested();

        var template = await findTemplate.RequireAsync(command.UserId, command.Id, cancellationToken);
        template.Update(command.Name, command.Template);
        await repository.UpdateAsync(template, cancellationToken);
    }
}
