using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed class ListParametersHandler(
    FindTemplateHandler findTemplate, IParameterRepository repository)
{
    public async Task<IReadOnlyList<TemplateParameter>> HandleAsync(
        ListParametersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        await findTemplate.RequireAsync(query.UserId, query.TemplateId, cancellationToken);
        return await repository.ListAsync(query.UserId, query.TemplateId, cancellationToken);
    }
}
