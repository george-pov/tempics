using TP.Domain.Templates;

namespace TP.Application.Images;

public sealed record CreateImageCommand(
    Guid UserId,
    Guid TemplateId,
    IReadOnlyList<ParameterValue> Values);
