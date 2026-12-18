using TP.Domain.Assets;

namespace TP.Application.Assets;

public interface IAssetRepository
{
    Task CreateAsync(
        Guid userId, AssetKey key, DecodedAsset image, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid userId, AssetKey key, CancellationToken cancellationToken);

    Task<AssetContent?> FindAsync(Guid userId, AssetKey key, CancellationToken cancellationToken);

    Task<IReadOnlyList<AssetSummary>> ListAsync(Guid userId, CancellationToken cancellationToken);
}
