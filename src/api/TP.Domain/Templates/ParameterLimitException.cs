namespace TP.Domain.Templates;

public sealed class ParameterLimitException() : Exception(
    $"A template can have up to {Template.MaxImageParameters} image parameters.");
