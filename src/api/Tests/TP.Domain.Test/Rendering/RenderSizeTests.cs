using TP.Domain.Rendering;
using Xunit;

namespace TP.Domain.Test.Rendering;

public sealed class RenderSizeTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(1200, 630)]
    [InlineData(1280, 720)]
    [InlineData(1080, 1080)]
    [InlineData(3840, 2160)]
    [InlineData(2160, 3840)]
    [InlineData(4096, 2025)]
    [InlineData(2025, 4096)]
    public void Constructor_ValidSize_PreservesDimensions(int width, int height)
    {
        var size = new RenderSize(width, height);

        Assert.Equal(width, size.Width);
        Assert.Equal(height, size.Height);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, -1)]
    [InlineData(1.5, 1)]
    [InlineData(1, double.NaN)]
    [InlineData(double.PositiveInfinity, 1)]
    [InlineData(4097, 1)]
    [InlineData(1, 4097)]
    [InlineData(4096, 2026)]
    [InlineData(3840, 2161)]
    public void Constructor_InvalidSize_Throws(double width, double height)
    {
        Assert.Throws<InvalidRenderSizeException>(() => new RenderSize(width, height));
    }
}
