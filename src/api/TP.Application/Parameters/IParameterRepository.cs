using TP.Domain.Templates;

namespace TP.Application.Parameters;

public interface IParameterRepository
{
    Task<IReadOnlyList<TemplateParameter>> ListAsync(Guid userId, Guid templateId, CancellationToken cancellationToken);

    Task CreateAsync(Guid userId, Guid templateId, TemplateParameter parameter, CancellationToken cancellationToken);

    Task<bool> RenameAsync(
        Guid userId, Guid templateId, Guid parameterId, string newName, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid userId, Guid templateId, Guid parameterId, CancellationToken cancellationToken);
}
