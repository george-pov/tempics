namespace TP.Application.Parameters;

public sealed record CreateParameterCommand(Guid UserId, Guid TemplateId, string? Name);
