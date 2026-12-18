using TP.Domain.Assets;

namespace TP.Application.Assets;

public sealed class FindAssetHandler(IAssetRepository repository)
{
    public async Task<AssetContent?> HandleAsync(Guid userId, AssetKey key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var asset = await repository.FindAsync(userId, key, cancellationToken);
        if (asset is not null && !ImageUploadPolicy.Supports(asset.ContentType))
        {
            throw new AssetUnavailableException();
        }

        return asset;
    }
}
