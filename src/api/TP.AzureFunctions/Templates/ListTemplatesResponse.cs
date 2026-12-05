namespace TP.AzureFunctions.Templates;

public sealed record ListTemplatesResponse(IReadOnlyList<TemplateSummaryResponse> Items);
