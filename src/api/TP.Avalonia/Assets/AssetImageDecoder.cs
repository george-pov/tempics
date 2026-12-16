using SkiaSharp;
using TP.Application.Assets;
using TP.Application.Rendering;

namespace TP.Avalonia.Assets;

public sealed class AssetImageDecoder : IAssetDecoder
{
    public DecodedAsset Decode(ReadOnlyMemory<byte> imageBytes)
    {
        using var data = SKData.CreateCopy(imageBytes.Span);
        using var codec = SKCodec.Create(data) ?? throw new AssetInputException();
        var contentType = codec.EncodedFormat switch
        {
            SKEncodedImageFormat.Png => ImageContentTypes.Png,
            SKEncodedImageFormat.Jpeg => ImageContentTypes.Jpeg,
            SKEncodedImageFormat.Webp => ImageContentTypes.Webp,
            SKEncodedImageFormat.Bmp => ImageContentTypes.Bmp,
            _ => throw new AssetInputException(AssetInputError.Unsupported)
        };

        var info = codec.Info;
        if (info.Width > CreateAssetHandler.MaxDimension || info.Height > CreateAssetHandler.MaxDimension)
        {
            throw new AssetInputException();
        }

        using var bitmap = new SKBitmap(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            throw new AssetInputException();
        }

        var bytes = Encode(bitmap, codec.EncodedFormat);
        return new DecodedAsset(bitmap.Width, bitmap.Height, contentType, bytes);
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format)
    {
        if (format == SKEncodedImageFormat.Bmp)
        {
            return BmpEncoder.Encode(bitmap);
        }

        using var encoded = bitmap.Encode(format, 100) ?? throw new AssetInputException();
        return encoded.ToArray();
    }
}
