using System.Globalization;
using System.Xml;
using TP.Domain.Rendering;

namespace TP.Application.Rendering;

public static class RenderSizeReader
{
    public static RenderSize Read(Stream axaml)
    {
        using var reader = XmlReader.Create(axaml, new XmlReaderSettings { XmlResolver = null });
        reader.MoveToContent();
        var width = ParseDimension(reader.GetAttribute("Width"));
        var height = ParseDimension(reader.GetAttribute("Height"));
        return new RenderSize(width, height);
    }

    private static double ParseDimension(string? value)
    {
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels))
        {
            throw new InvalidRenderSizeException();
        }

        return pixels;
    }
}
