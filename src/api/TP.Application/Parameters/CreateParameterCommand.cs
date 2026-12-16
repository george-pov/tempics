using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed record CreateParameterCommand(Guid UserId, Guid TemplateId, string Name, ParameterType ParameterType);
