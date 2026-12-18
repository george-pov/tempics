using System.Text;
using TP.Application.Rendering;
using TP.Domain.Rendering;
using Xunit;

namespace TP.Application.Test.Rendering;

public sealed class RenderSizeReaderTests
{
    [Fact]
    public void Read_ValidRoot_UsesRootDimensions()
    {
        using var stream = Markup("""
            <UserControl xmlns="https://github.com/avaloniaui" Width="1200.0" Height="630">
              <Grid Width="5000" Height="5000" />
            </UserControl>
            """);

        var size = RenderSizeReader.Read(stream);

        Assert.Equal(1200, size.Width);
        Assert.Equal(630, size.Height);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Width='1200'")]
    [InlineData("Height='630'")]
    [InlineData("Width='Auto' Height='630'")]
    [InlineData("Width='1.5' Height='1'")]
    [InlineData("Width='4096' Height='2026'")]
    public void Read_InvalidRoot_RejectsSize(string attributes)
    {
        using var stream = Markup($"<Border {attributes}><Grid Width='10' Height='10'/></Border>");

        Assert.Throws<InvalidRenderSizeException>(() => RenderSizeReader.Read(stream));
    }

    private static MemoryStream Markup(string axaml) => new(Encoding.UTF8.GetBytes(axaml));
}
