using SkiaSharp;
using TP.Application.Assets;

namespace TP.Avalonia.Assets;

// Skia decodes BMP but does not encode it. Write a top-down BGRA bitmap
// directly from the decoded pixels, without copying any input headers.
internal static class BmpEncoder
{
    private const int FileHeaderSize = 14;
    private const int InfoHeaderSize = 108;
    private const int PixelOffset = FileHeaderSize + InfoHeaderSize;

    public static byte[] Encode(SKBitmap bitmap)
    {
        var size = PixelOffset + bitmap.ByteCount;
        if (size > CreateAssetHandler.MaxImageBytes)
        {
            throw new AssetInputException(AssetInputError.TooLarge);
        }

        var bytes = new byte[size];
        using var stream = new MemoryStream(bytes);
        using var writer = new BinaryWriter(stream);
        writer.Write("BM"u8);
        writer.Write(size);
        writer.Write(0);
        writer.Write(PixelOffset);

        // BITMAPV4HEADER with explicit red, green, blue and alpha masks.
        writer.Write(InfoHeaderSize);
        writer.Write(bitmap.Width);
        writer.Write(-bitmap.Height);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(3); // BI_BITFIELDS
        writer.Write(bitmap.ByteCount);
        stream.Position = FileHeaderSize + 40;
        writer.Write(0x00ff0000);
        writer.Write(0x0000ff00);
        writer.Write(0x000000ff);
        writer.Write(0xff000000);
        writer.Write(0x73524742); // sRGB
        bitmap.GetPixelSpan().CopyTo(bytes.AsSpan(PixelOffset));
        return bytes;
    }
}
