namespace TP.AzureFunctions.Images;

public sealed record ImageSummaryResponse(
    Guid Id,
    string Filename,
    DateTimeOffset CreatedUtc,
    string TemplateName);
