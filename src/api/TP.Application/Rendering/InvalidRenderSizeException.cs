namespace TP.Application.Rendering;

public sealed class InvalidRenderSizeException() : Exception(
    $"Root Width and Height must be whole numbers from 1 to {RenderSize.MaxDimension} pixels, " +
    $"with at most {RenderSize.MaxPixels} pixels in total.");
