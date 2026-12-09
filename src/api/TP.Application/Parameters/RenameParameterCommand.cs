namespace TP.Application.Parameters;

public sealed record RenameParameterCommand(Guid UserId, Guid TemplateId, Guid ParameterId, string? NewName);
