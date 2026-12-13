using TP.Domain.Templates;

namespace TP.Application.Templates;

public sealed class FindTemplateHandler(ITemplateRepository repository)
{
    public async Task<Template> RequireAsync(
        Guid userId, Guid templateId, CancellationToken cancellationToken)
    {
        return await HandleAsync(new FindTemplateQuery(userId, templateId), cancellationToken)
            ?? throw new TemplateNotFoundException();
    }

    public async Task<Template?> HandleAsync(
        FindTemplateQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();

        if (query.UserId == Guid.Empty)
        {
            throw new TemplateInputException(TemplateInputError.InvalidUserId);
        }

        if (query.Id == Guid.Empty)
        {
            throw new TemplateInputException(TemplateInputError.InvalidId);
        }

        var template = await repository.FindAsync(query.UserId, query.Id, cancellationToken);
        if (template is not null &&
            (template.UserId != query.UserId || template.Id != query.Id))
        {
            throw new InvalidOperationException("The template result is invalid.");
        }

        return template;
    }
}
