using TP.Domain.Assets;

namespace TP.Application.Assets;

public sealed class CreateAssetHandler(IAssetDecoder decoder, IAssetRepository repository)
{
    public async Task<AssetSummary> HandleAsync(
        Guid userId, AssetKey key, ReadOnlyMemory<byte> imageBytes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ImageUploadPolicy.ValidateSize(imageBytes.Length);
        var image = decoder.Decode(imageBytes);
        ImageUploadPolicy.ValidateSize(image.ImageBytes.Length);

        await repository.CreateAsync(userId, key, image, cancellationToken);
        return new AssetSummary(key.Value, image.Width, image.Height);
    }
}
