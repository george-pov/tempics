using Moq;
using TP.Application.Assets;
using TP.Application.Rendering;
using Xunit;

namespace TP.Application.Test.Assets;

public sealed class AssetResolverTests
{
    private readonly Mock<IAssetRepository> _repository = new(MockBehavior.Strict);
    private readonly Guid _owner = Guid.NewGuid();
    private readonly AssetResolver _resolver;

    public AssetResolverTests()
    {
        _resolver = new AssetResolver(_repository.Object);
    }

    [Fact]
    public async Task ResolveAsync_RepeatedKeys_ReadsEachOwnerAssetOnce()
    {
        const string axaml = """
            <a:Grid xmlns:a="https://github.com/avaloniaui">
              <a:Image Source="{DynamicResource Asset_Logo_1}" />
              <a:Image Source="{DynamicResource Asset_logo_1}" />
              <a:Image Source="{DynamicResource Asset_Logo_1}" />
            </a:Grid>
            """;
        var token = TestContext.Current.CancellationToken;
        byte[] first = [1, 2];
        byte[] second = [3, 4];
        _repository.Setup(r => r.FindAsync(_owner, "Logo_1", token)).ReturnsAsync(new AssetContent(first, "image/png"));
        _repository.Setup(r => r.FindAsync(_owner, "logo_1", token)).ReturnsAsync(new AssetContent(second, "image/png"));

        var assets = await _resolver.ResolveAsync(_owner, axaml, token);

        Assert.Equal(2, assets.Count);
        Assert.Equal(first, assets["Logo_1"]);
        Assert.Equal(second, assets["logo_1"]);
        _repository.Verify(r => r.FindAsync(_owner, "Logo_1", token), Times.Once);
        _repository.Verify(r => r.FindAsync(_owner, "logo_1", token), Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_NoReferences_SkipsStorage()
    {
        const string axaml = """
            <Grid xmlns="https://github.com/avaloniaui">
              <!-- <Image Source="{DynamicResource Asset_Logo}" /> -->
              <TextBlock Text="{DynamicResource Asset_Logo}" />
              <Image xmlns="urn:other" Source="{DynamicResource Asset_Logo}" />
              <Image Source="{DynamicResource ThemeIcon}" />
              <Image Source="{DynamicResource ThemeAsset_Logo}" />
            </Grid>
            """;

        var assets = await _resolver.ResolveAsync(_owner, axaml, TestContext.Current.CancellationToken);

        Assert.Empty(assets);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("<Image Source='{DynamicResource Asset_}'/>")]
    [InlineData("<Image Source='{DynamicResource Asset_1Logo}'/>")]
    [InlineData("<Image Source='{DynamicResource Asset_bad/key}'/>")]
    [InlineData("<Image Source='{DynamicResource Asset_Logo}extra'/>")]
    [InlineData("<Image Source='{StaticResource Asset_Logo}'/>")]
    [InlineData("<Image Source='[[Picture]]'/>")]
    [InlineData("<Image x:Key='Asset_Logo'/>")]
    [InlineData("<Image Source='{DynamicResource Asset_B}'/><Image Source='{DynamicResource Asset_C}'/>" +
        "<Image Source='{DynamicResource Asset_D}'/><Image Source='{DynamicResource Asset_E}'/>")]
    public async Task ResolveAsync_InvalidReference_RejectsBeforeAnyRead(string invalid)
    {
        var axaml = $$"""
            <Grid xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Image Source="{DynamicResource Asset_Logo}"/>
              {{invalid}}
            </Grid>
            """;

        await Assert.ThrowsAsync<AssetReferenceException>(() =>
            _resolver.ResolveAsync(_owner, axaml, TestContext.Current.CancellationToken));
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("<Grid>")]
    [InlineData("<!DOCTYPE Grid><Grid/>")]
    public async Task ResolveAsync_InvalidXml_RejectsBeforeReading(string axaml)
    {
        await Assert.ThrowsAsync<RenderImageException>(() =>
            _resolver.ResolveAsync(_owner, axaml, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ResolveAsync_StorageUnavailable_PropagatesFailure()
    {
        const string axaml = """
            <Image xmlns="https://github.com/avaloniaui" Source="{DynamicResource Asset_Logo}"/>
            """;
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(r => r.FindAsync(_owner, "Logo", token)).ThrowsAsync(new AssetUnavailableException());

        await Assert.ThrowsAsync<AssetUnavailableException>(() => _resolver.ResolveAsync(_owner, axaml, token));
    }

    [Fact]
    public async Task ResolveAsync_MissingAsset_RejectsReference()
    {
        const string axaml = """
            <Image xmlns="https://github.com/avaloniaui" Source="{DynamicResource Asset_Logo}"/>
            """;
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(r => r.FindAsync(_owner, "Logo", token)).ReturnsAsync((AssetContent?)null);

        await Assert.ThrowsAsync<AssetReferenceException>(() => _resolver.ResolveAsync(_owner, axaml, token));
    }
}
