using System.Text;
using Moq;
using TP.Application.Assets;
using TP.Application.Rendering;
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
    public async Task HandleAsync_StorageUnavailable_RejectsBeforeRender()
    {
        var token = TestContext.Current.CancellationToken;
        _assets.Setup(store => store.FindAsync(_owner, "Logo", token)).ThrowsAsync(new AssetUnavailableException());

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
        var error = await Assert.ThrowsAsync<PreviewInputException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), CancellationToken.None));

        Assert.Equal(PreviewInputError.Invalid, error.Error);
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
        var markup = "<Border />".PadRight(2_048);

        await _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), CancellationToken.None);

        _renderer.Verify(mock => mock.RenderAsync(It.Is<ReadOnlyMemory<byte>>(bytes =>
            Enumerable.SequenceEqual(bytes.ToArray(), Encoding.UTF8.GetBytes(markup))),
            It.IsAny<IReadOnlyDictionary<string, byte[]>>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_TemplateAboveCharacterLimit_RejectsWithoutRendering()
    {
        var markup = new string('a', 2_049);

        var error = await Assert.ThrowsAsync<PreviewInputException>(() =>
            _handler.HandleAsync(new RenderPreviewQuery(_owner, markup), CancellationToken.None));

        Assert.Equal(PreviewInputError.TooLarge, error.Error);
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
