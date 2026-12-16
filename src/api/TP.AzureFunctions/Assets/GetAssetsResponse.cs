namespace TP.AzureFunctions.Assets;

public sealed record GetAssetsResponse(IReadOnlyList<AssetSummaryResponse> Items);
