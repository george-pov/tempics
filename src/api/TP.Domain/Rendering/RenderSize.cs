namespace TP.Domain.Rendering;

public sealed record RenderSize
{
    public const int MaxDimension = 4096;
    public const int MaxPixels = 8_294_400;

    public RenderSize(double width, double height)
    {
        if (!IsValidDimension(width) || !IsValidDimension(height) || width * height > MaxPixels)
        {
            throw new InvalidRenderSizeException();
        }

        Width = (int)width;
        Height = (int)height;
    }

    public int Width { get; }
    public int Height { get; }

    private static bool IsValidDimension(double pixels) =>
        double.IsInteger(pixels) && pixels is >= 1 and <= MaxDimension;
}
