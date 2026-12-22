using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed class ListParametersHandler(FindTemplateHandler findTemplate)
{
    public async Task<IReadOnlyList<TemplateParameter>> HandleAsync(
        ListParametersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var template = await findTemplate.RequireAsync(query.UserId, query.TemplateId, cancellationToken);
        return template.Parameters;
    }
}
