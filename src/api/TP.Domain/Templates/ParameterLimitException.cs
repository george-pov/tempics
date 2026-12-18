namespace TP.Domain.Templates;

public sealed class ParameterLimitException() : Exception(
    $"A template can have up to {TemplateParameters.MaxImages} image parameters.");
