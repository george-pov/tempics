using System.Globalization;
using System.Xml;

namespace TP.Application.Rendering;

public sealed record RenderSize
{
    public const int MaxDimension = 4096;
    public const int MaxPixels = 8_294_400;

    private RenderSize(int width, int height)
    {
        if (width * height > MaxPixels)
        {
            throw new InvalidRenderSizeException();
        }

        Width = width;
        Height = height;
    }

    public int Width { get; }
    public int Height { get; }

    public static RenderSize Read(Stream axaml)
    {
        using var reader = XmlReader.Create(axaml, new XmlReaderSettings { XmlResolver = null });
        reader.MoveToContent();
        var width = ParseDimension(reader.GetAttribute("Width"));
        var height = ParseDimension(reader.GetAttribute("Height"));
        return new RenderSize(width, height);
    }

    private static int ParseDimension(string? value)
    {
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels) ||
            !double.IsInteger(pixels) || pixels is < 1 or > MaxDimension)
        {
            throw new InvalidRenderSizeException();
        }

        return (int)pixels;
    }
}
