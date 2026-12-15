namespace TP.AzureFunctions.Images;

public sealed record CreateImageRequest(
    Guid TemplateId,
    IReadOnlyList<ParameterValueRequest>? Values = null);
