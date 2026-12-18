using TP.Domain.Templates;

namespace TP.Application.Parameters;

public sealed record ParameterSnapshot(TemplateParameters Parameters, string? Version);
