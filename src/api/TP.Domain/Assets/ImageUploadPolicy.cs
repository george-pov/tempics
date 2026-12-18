using System.Diagnostics.CodeAnalysis;

namespace TP.Domain.Assets;

public static class ImageUploadPolicy
{
    public const int MaxImageBytes = 5 * 1024 * 1024;
    public const int MaxDimension = 2048;

    public static void ValidateSize(long size)
    {
        if (size <= 0)
        {
            throw new AssetInputException();
        }

        if (size > MaxImageBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }
    }

    public static bool HasValidDimensions(int width, int height) =>
        width is > 0 and <= MaxDimension && height is > 0 and <= MaxDimension;

    public static bool Supports([NotNullWhen(true)] string? contentType) =>
        contentType is ImageContentTypes.Png or ImageContentTypes.Jpeg or ImageContentTypes.Webp or ImageContentTypes.Bmp;
}
