namespace TP.AzureFunctions.Images;

public sealed record GetImagesResponse(IReadOnlyList<ImageSummaryResponse> Items);
