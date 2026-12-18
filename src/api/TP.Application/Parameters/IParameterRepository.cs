using TP.Domain.Templates;

namespace TP.Application.Parameters;

public interface IParameterRepository
{
    Task<ParameterSnapshot> GetAsync(Guid userId, Guid templateId, CancellationToken cancellationToken);

    Task CreateAsync(
        Guid userId, Guid templateId, TemplateParameter parameter, string? version, CancellationToken cancellationToken);

    Task<bool> RenameAsync(
        Guid userId, Guid templateId, TemplateParameter parameter, string? version, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid userId, Guid templateId, Guid parameterId, CancellationToken cancellationToken);
}
