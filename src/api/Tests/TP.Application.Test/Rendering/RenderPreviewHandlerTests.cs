using System.Text;
using Moq;
using TP.Application.Assets;
using TP.Application.Rendering;
using TP.Domain.Assets;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Rendering;

public sealed class RenderPreviewHandlerTests
{
    private const string Markup = "<TextBlock Text=\"Caf\u00E9\" />";
    private const string WithLogo = """
        <Image xmlns="https://github.com/avaloniaui" Source="{DynamicResource Asset_Logo}" />
        """;

    private readonly Guid _owner = Guid.NewGuid();
    private readonly Mock<IAssetRepository> _assets = new(MockBehavior.Strict);
    private readonly Mock<IAxamlRenderer> _renderer;
    private readonly RenderPreviewHandler _handler;

    public RenderPreviewHandlerTests()
    {
        _renderer = new Mock<IAxamlRenderer>(MockBehavior.Strict);
        _handler = new RenderPreviewHandler(new ImageResourceResolver(_assets.Object), _renderer.Object);
    }

    [Fact]
    public async Task HandleAsync_ImageParameter_RendersOriginalMarkupWithPlaceholder()
    {
        const string markup = """
            <Grid xmlns="https://github.com/avaloniaui">
              <Image Source="{DynamicResource Parameter_Photo}" />
              <TextBlock Text="[[Name]]" />
            </Grid>
            """;
        var token = TestContext.Current.CancellationToken;
        byte[] pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
        _renderer.Setup(r => r.RenderAsync(
                It.Is<ReadOnlyMemory<byte>>(bytes => Encoding.UTF8.GetString(bytes.ToArray()) == markup),
                It.Is<IReadOnlyDictionary<string, byte[]>>(resources =>
                    resources["Parameter_Photo"].Take(pngSignature.Length).SequenceEqual(pngSignature)), token))
            .ReturnsAsync(new RenderImageResult([1]))
            .Verifiable();

        await _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), token);

        _renderer.Verify();
        _assets.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_StorageUnavailable_RejectsBeforeRender()
    {
        var token = TestContext.Current.CancellationToken;
        _assets.Setup(store => store.FindAsync(_owner, AssetKey.Parse("Logo"), token))
            .ThrowsAsync(new AssetUnavailableException());

        await Assert.ThrowsAsync<AssetUnavailableException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, WithLogo), token));

        _renderer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_ValidMarkup_PassesUtf8ToRenderer()
    {
        var expected = new RenderImageResult([1, 2, 3]);
        _renderer.Setup(mock => mock.RenderAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.Is<IReadOnlyDictionary<string, byte[]>>(assets => assets.Count == 0),
            CancellationToken.None))
            .ReturnsAsync(expected);

        var result = await _handler.HandleAsync(new RenderPreviewQuery(_owner, Markup), CancellationToken.None);

        _renderer.Verify(mock => mock.RenderAsync(It.Is<ReadOnlyMemory<byte>>(bytes =>
            Enumerable.SequenceEqual(bytes.ToArray(), Encoding.UTF8.GetBytes(Markup))),
            It.IsAny<IReadOnlyDictionary<string, byte[]>>(), CancellationToken.None), Times.Once);
        Assert.Same(expected, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n  ")]
    public async Task HandleAsync_BlankMarkup_RejectsWithoutRendering(string? markup)
    {
        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), CancellationToken.None));

        Assert.Equal(TemplateInputError.EmptyTemplate, error.Error);
        _renderer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_PlainTemplate_SkipsAssetLookup()
    {
        const string markup = "<Border />";
        _renderer.Setup(mock => mock.RenderAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.Is<IReadOnlyDictionary<string, byte[]>>(assets => assets.Count == 0),
            CancellationToken.None))
            .ReturnsAsync(new RenderImageResult([1]));

        await _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), CancellationToken.None);

        _renderer.Verify(mock => mock.RenderAsync(It.Is<ReadOnlyMemory<byte>>(bytes =>
            Enumerable.SequenceEqual(bytes.ToArray(), Encoding.UTF8.GetBytes(markup))),
            It.IsAny<IReadOnlyDictionary<string, byte[]>>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_TemplateAtCharacterLimit_Renders()
    {
        _renderer.Setup(mock => mock.RenderAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.Is<IReadOnlyDictionary<string, byte[]>>(assets => assets.Count == 0),
            CancellationToken.None))
            .ReturnsAsync(new RenderImageResult([1]));
        var markup = "<Border />".PadRight(32_768);

        await _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), CancellationToken.None);

        _renderer.Verify(mock => mock.RenderAsync(It.Is<ReadOnlyMemory<byte>>(bytes =>
            Enumerable.SequenceEqual(bytes.ToArray(), Encoding.UTF8.GetBytes(markup))),
            It.IsAny<IReadOnlyDictionary<string, byte[]>>(), CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData('a')]
    [InlineData(' ')]
    public async Task HandleAsync_TemplateAboveCharacterLimit_RejectsWithoutRendering(char character)
    {
        var markup = new string(character, 32_769);

        var error = await Assert.ThrowsAsync<TemplateInputException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), CancellationToken.None));

        Assert.Equal(TemplateInputError.TemplateTooLarge, error.Error);
        _renderer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_CanceledBeforeRender_DoesNotRender()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, Markup), cancellation.Token));

        _renderer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_CanceledByRenderer_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        _renderer.Setup(mock => mock.RenderAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.Is<IReadOnlyDictionary<string, byte[]>>(assets => assets.Count == 0),
            cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, Markup), cancellation.Token));

        Assert.Equal(cancellation.Token, error.CancellationToken);
    }

    [Fact]
    public async Task HandleAsync_EmptyRendererOutput_Rejects()
    {
        _renderer.Setup(mock => mock.RenderAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.Is<IReadOnlyDictionary<string, byte[]>>(assets => assets.Count == 0),
            CancellationToken.None))
            .ReturnsAsync(new RenderImageResult([]));

        await Assert.ThrowsAsync<RenderImageException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, Markup), CancellationToken.None));
    }
}
