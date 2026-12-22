using TP.Domain.Assets;
using TP.Domain.Templates;
using Xunit;

namespace TP.Domain.Test.Templates;

public sealed class ParameterValueTests
{
    [Fact]
    public void Constructor_Text_PreservesWhitespace()
    {
        const string text = "  Sam \r\n";

        var value = new ParameterValue("Guest", text);

        Assert.Equal("Guest", value.Name);
        Assert.Equal(ParameterType.Text, value.ParameterType);
        Assert.Equal(text, value.Text);
        Assert.True(value.ImageBytes.IsEmpty);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\r\n")]
    public void Constructor_BlankText_RejectsValue(string? text)
    {
        Assert.Throws<ParameterInputException>(() => new ParameterValue("Guest", text));
    }

    [Fact]
    public void Constructor_EmptyImage_RejectsValue()
    {
        Assert.Throws<ParameterInputException>(() => new ParameterValue("Guest", ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public void Constructor_OversizedImage_RejectsBeforeDecoding()
    {
        var bytes = new byte[5 * 1024 * 1024 + 1];

        var error = Assert.Throws<AssetInputException>(() => new ParameterValue("Guest", bytes));

        Assert.Equal(AssetInputError.TooLarge, error.Error);
    }

    [Fact]
    public void Constructor_InvalidName_RejectsText()
    {
        Assert.Throws<ParameterInputException>(() => new ParameterValue(" Guest ", "Sam"));
    }

    [Fact]
    public void Constructor_InvalidName_RejectsImage()
    {
        Assert.Throws<ParameterInputException>(() => new ParameterValue(" Guest ", new byte[] { 1 }));
    }
}
