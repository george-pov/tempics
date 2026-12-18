using TP.Domain.Assets;
using TP.Domain.Templates;
using Xunit;

namespace TP.Domain.Test.Templates;

public sealed class TemplateReferencesTests
{
    private readonly TemplateReferences _references = new();

    [Fact]
    public void AddAsset_FourDistinctKeys_AllowsRepeatedKeyAndImageParameter()
    {
        _references.AddAsset("Logo");
        _references.AddAsset("logo");
        _references.AddAsset("Banner");
        _references.AddAsset("Background");

        _references.AddAsset("Logo");
        _references.AddImageParameter("Logo");

        Assert.Equal(4, _references.AssetKeys.Count);
        Assert.Equal("Logo", Assert.Single(_references.ImageParameters));
    }

    [Fact]
    public void AddAsset_FifthDistinctKey_RejectsWithoutAdding()
    {
        _references.AddAsset("A");
        _references.AddAsset("B");
        _references.AddAsset("C");
        _references.AddAsset("D");

        Assert.Throws<AssetReferenceException>(() => _references.AddAsset("a"));
        Assert.DoesNotContain(AssetKey.Parse("a"), _references.AssetKeys);
    }

    [Theory]
    [InlineData("Logo ")]
    [InlineData(" Logo")]
    [InlineData("1Logo")]
    public void AddAsset_InvalidKey_RejectsReference(string name)
    {
        Assert.Throws<AssetReferenceException>(() => _references.AddAsset(name));
    }

    [Fact]
    public void AddImageParameter_RepeatedNames_KeepsDistinctCase()
    {
        _references.AddImageParameter("Photo");
        _references.AddImageParameter("Photo");
        _references.AddImageParameter("photo");

        Assert.Equal(2, _references.ImageParameters.Count);
    }

    [Theory]
    [InlineData(" Photo")]
    [InlineData("Photo ")]
    [InlineData("1Photo")]
    public void AddImageParameter_InvalidName_IgnoresReference(string name)
    {
        _references.AddImageParameter(name);

        Assert.Empty(_references.ImageParameters);
    }

    [Theory]
    [InlineData("[[Photo]]")]
    [InlineData("Photo_[[Name]]")]
    public void ValidateImageSource_TextToken_RejectsReference(string source)
    {
        Assert.Throws<AssetReferenceException>(() => TemplateReferences.ValidateImageSource(source));
    }
}
