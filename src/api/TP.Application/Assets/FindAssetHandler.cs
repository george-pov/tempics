using TP.Application.Rendering;
using TP.Domain;

namespace TP.Application.Assets;

public sealed class FindAssetHandler(IAssetRepository repository)
{
    public async Task<AssetContent?> HandleAsync(Guid userId, string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!NameValidator.TryParse(key, out var normalizedKey))
        {
            throw new AssetInputException();
        }

        var asset = await repository.FindAsync(userId, normalizedKey, cancellationToken);
        if (asset is not null && asset.ContentType is not
            (ImageContentTypes.Png or ImageContentTypes.Jpeg or ImageContentTypes.Webp or ImageContentTypes.Bmp))
        {
            throw new AssetUnavailableException();
        }

        return asset;
    }
}
