namespace TP.Application.Assets;

public interface IAssetRepository
{
    Task CreateAsync(
        Guid userId, string key, DecodedAsset image, CancellationToken cancellationToken);

    Task<AssetContent?> FindAsync(Guid userId, string key, CancellationToken cancellationToken);

    Task<IReadOnlyList<AssetSummary>> ListAsync(Guid userId, CancellationToken cancellationToken);
}
