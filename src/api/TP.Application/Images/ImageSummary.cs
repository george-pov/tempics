namespace TP.Application.Images;

public sealed record ImageSummary(Guid Id, string Filename, DateTimeOffset CreatedUtc, string TemplateName);
