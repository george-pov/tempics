namespace TP.AzureFunctions.Images;

public sealed record ListImagesResponse(IReadOnlyList<ImageSummaryResponse> Items);
