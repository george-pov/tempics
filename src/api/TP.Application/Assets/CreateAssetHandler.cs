using TP.Domain;

namespace TP.Application.Assets;

public sealed class CreateAssetHandler(IAssetDecoder decoder, IAssetRepository repository)
{
    public const int MaxImageBytes = 5 * 1024 * 1024;
    public const int MaxDimension = 2048;

    public async Task<AssetSummary> HandleAsync(
        Guid userId, string key, ReadOnlyMemory<byte> imageBytes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!NameValidator.TryParse(key, out var normalizedKey) || imageBytes.IsEmpty)
        {
            throw new AssetInputException();
        }

        ValidateSize(imageBytes.Length);
        var image = decoder.Decode(imageBytes);
        ValidateSize(image.ImageBytes.Length);

        await repository.CreateAsync(userId, normalizedKey, image, cancellationToken);
        return new AssetSummary(normalizedKey, image.Width, image.Height);
    }

    private static void ValidateSize(int size)
    {
        if (size > MaxImageBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }
    }
}
