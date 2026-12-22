using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed record UpdateParameterCommand(
    Guid UserId, Guid TemplateId, string OriginalName, string? Name, ParameterType? ParameterType);
