using TP.Domain.Assets;
using Xunit;

namespace TP.Domain.Test.Assets;

public sealed class AssetKeyTests
{
    [Fact]
    public void Parse_PaddedKey_TrimsWithoutChangingCase()
    {
        var key = AssetKey.Parse("  Logo_1  ");

        Assert.Equal("Logo_1", key.Value);
        Assert.Equal(AssetKey.Parse("Logo_1"), key);
        Assert.NotEqual(AssetKey.Parse("logo_1"), key);
    }

    [Fact]
    public void Parse_MaximumLength_AcceptsKey()
    {
        var value = new string('A', 64);

        Assert.Equal(value, AssetKey.Parse(value).Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1Logo")]
    [InlineData("Logo.png")]
    [InlineData("nested/Logo")]
    [InlineData("../Logo")]
    [InlineData("My Logo")]
    [InlineData("A1234567890123456789012345678901234567890123456789012345678901234")]
    public void Parse_InvalidKey_RejectsInput(string? key)
    {
        var error = Assert.Throws<AssetInputException>(() => AssetKey.Parse(key));

        Assert.Equal(AssetInputError.Invalid, error.Error);
    }
}
