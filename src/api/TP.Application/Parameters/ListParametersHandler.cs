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
        var snapshot = await repository.GetAsync(query.UserId, query.TemplateId, cancellationToken);
        return snapshot.Parameters.Items;
    }
}
