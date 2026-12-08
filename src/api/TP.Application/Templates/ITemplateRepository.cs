using TP.Domain.Templates;

namespace TP.Application.Templates;

public interface ITemplateRepository
{
    Task CreateAsync(Template template, CancellationToken cancellationToken);

    Task<IReadOnlyList<TemplateSummary>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<Template?> FindAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken);

    Task<bool> UpdateAsync(Template template, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken);
}
