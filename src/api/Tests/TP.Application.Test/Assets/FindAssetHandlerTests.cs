using Moq;
using TP.Application.Assets;
using TP.Domain.Assets;
using Xunit;

namespace TP.Application.Test.Assets;

public sealed class FindAssetHandlerTests
{
    private readonly Mock<IAssetRepository> _repository = new(MockBehavior.Strict);
    private readonly Guid _owner = Guid.NewGuid();
    private readonly AssetKey _key = AssetKey.Parse("Logo_1");
    private readonly FindAssetHandler _handler;

    public FindAssetHandlerTests()
    {
        _handler = new FindAssetHandler(_repository.Object);
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData(null)]
    public async Task HandleAsync_ValidKey_ReturnsOwnedContentOrNull(string? type)
    {
        var token = TestContext.Current.CancellationToken;
        var asset = type is null ? null : new AssetContent([1, 2], type);
        _repository.Setup(r => r.FindAsync(_owner, _key, token)).ReturnsAsync(asset);

        var result = await _handler.HandleAsync(_owner, _key, token);

        Assert.Equal(asset, result);
        _repository.Verify(r => r.FindAsync(_owner, _key, token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Cancelled_SkipsStorage()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _handler.HandleAsync(_owner, _key, new CancellationToken(true)));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_InvalidType_ThrowsAssetUnavailable()
    {
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(r => r.FindAsync(_owner, _key, token)).ReturnsAsync(new AssetContent([1], "text/html"));

        await Assert.ThrowsAsync<AssetUnavailableException>(() => _handler.HandleAsync(_owner, _key, token));
    }

    [Fact]
    public async Task HandleAsync_StorageFailure_PropagatesUnavailable()
    {
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(r => r.FindAsync(_owner, _key, token)).ThrowsAsync(new AssetUnavailableException());

        await Assert.ThrowsAsync<AssetUnavailableException>(() => _handler.HandleAsync(_owner, _key, token));
    }
}
