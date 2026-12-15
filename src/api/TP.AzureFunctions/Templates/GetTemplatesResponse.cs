namespace TP.AzureFunctions.Templates;

public sealed record GetTemplatesResponse(IReadOnlyList<TemplateSummaryResponse> Items);
