using System.Text;
using TP.Application.Rendering;
using Xunit;

namespace TP.Application.Test.Rendering;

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
    public void Read_ValidRoot_UsesRootDimensions(int width, int height)
    {
        using var stream = Markup($"""
            <UserControl xmlns="https://github.com/avaloniaui" Width="{width}" Height="{height}">
              <Grid Width="5000" Height="5000" />
            </UserControl>
            """);

        var size = RenderSize.Read(stream);

        Assert.Equal(width, size.Width);
        Assert.Equal(height, size.Height);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Width='1200'")]
    [InlineData("Height='630'")]
    [InlineData("Width='Auto' Height='630'")]
    [InlineData("Width='0' Height='1'")]
    [InlineData("Width='1' Height='-1'")]
    [InlineData("Width='1.5' Height='1'")]
    [InlineData("Width='1' Height='NaN'")]
    [InlineData("Width='Infinity' Height='1'")]
    [InlineData("Width='4097' Height='1'")]
    [InlineData("Width='1' Height='4097'")]
    [InlineData("Width='4096' Height='2026'")]
    [InlineData("Width='3840' Height='2161'")]
    public void Read_InvalidRoot_RejectsSize(string attributes)
    {
        using var stream = Markup($"<Border {attributes}><Grid Width='10' Height='10'/></Border>");

        Assert.Throws<InvalidRenderSizeException>(() => RenderSize.Read(stream));
    }

    private static MemoryStream Markup(string axaml) => new(Encoding.UTF8.GetBytes(axaml));
}
