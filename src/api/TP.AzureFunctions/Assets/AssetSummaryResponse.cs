using TP.Application.Assets;

namespace TP.AzureFunctions.Assets;

public sealed record AssetSummaryResponse(string Key, int Width, int Height)
{
    public static AssetSummaryResponse Map(AssetSummary asset) =>
        new(asset.Key, asset.Width, asset.Height);
}
