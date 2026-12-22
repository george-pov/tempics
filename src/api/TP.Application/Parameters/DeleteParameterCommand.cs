namespace TP.Application.Parameters;

public sealed record DeleteParameterCommand(Guid UserId, Guid TemplateId, string Name);
