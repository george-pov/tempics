namespace TP.Application.Images;

public sealed record CreateImageCommand(
    Guid UserId,
    Guid TemplateId,
    IReadOnlyList<ParameterValue> Values);
