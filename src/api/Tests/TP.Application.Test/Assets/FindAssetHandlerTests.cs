using Moq;
using TP.Application.Assets;
using Xunit;

namespace TP.Application.Test.Assets;

public sealed class FindAssetHandlerTests
{
    private readonly Mock<IAssetRepository> _repository = new(MockBehavior.Strict);
    private readonly Guid _owner = Guid.NewGuid();
    private readonly FindAssetHandler _handler;

    public FindAssetHandlerTests()
    {
        _handler = new FindAssetHandler(_repository.Object);
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    [InlineData("image/webp")]
    [InlineData("image/bmp")]
    [InlineData(null)]
    public async Task HandleAsync_ValidKey_ReturnsOwnedContentOrNull(string? type)
    {
        var token = TestContext.Current.CancellationToken;
        var asset = type is null ? null : new AssetContent([1, 2], type);
        _repository.Setup(r => r.FindAsync(_owner, "Logo_1", token)).ReturnsAsync(asset);

        var result = await _handler.HandleAsync(_owner, " Logo_1 ", token);

        Assert.Equal(asset, result);
        _repository.Verify(r => r.FindAsync(_owner, "Logo_1", token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_InvalidKey_SkipsStorage()
    {
        await Assert.ThrowsAsync<AssetInputException>(() =>
            _handler.HandleAsync(_owner, "../Logo", TestContext.Current.CancellationToken));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_Cancelled_SkipsStorage()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(_owner, "Logo", new CancellationToken(true)));
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("")]
    [InlineData("image/svg+xml")]
    [InlineData("text/html")]
    public async Task HandleAsync_InvalidType_ThrowsAssetUnavailable(string type)
    {
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(r => r.FindAsync(_owner, "Logo", token)).ReturnsAsync(new AssetContent([1], type));

        await Assert.ThrowsAsync<AssetUnavailableException>(() => _handler.HandleAsync(_owner, "Logo", token));
    }

    [Fact]
    public async Task HandleAsync_StorageFailure_PropagatesUnavailable()
    {
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(r => r.FindAsync(_owner, "Logo", token)).ThrowsAsync(new AssetUnavailableException());

        await Assert.ThrowsAsync<AssetUnavailableException>(() => _handler.HandleAsync(_owner, "Logo", token));
    }
}
