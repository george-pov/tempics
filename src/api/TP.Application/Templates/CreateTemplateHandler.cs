using TP.Domain.Templates;

namespace TP.Application.Templates;

public sealed class CreateTemplateHandler(ITemplateRepository repository)
{
    public async Task<CreateTemplateResult> HandleAsync(
        CreateTemplateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        cancellationToken.ThrowIfCancellationRequested();

        if (command.UserId == Guid.Empty)
        {
            throw new TemplateInputException(TemplateInputError.InvalidUserId);
        }

        var template = Template.Create(command.UserId, Guid.NewGuid(), command.Name, command.Template);

        await repository.CreateAsync(template, cancellationToken);
        return new CreateTemplateResult(template.Id, template.Name);
    }
}
