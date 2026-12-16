using Moq;
using TP.Application.Assets;
using Xunit;

namespace TP.Application.Test.Assets;

public sealed class CreateAssetHandlerTests
{
    private readonly Mock<IAssetDecoder> _decoder = new(MockBehavior.Strict);
    private readonly CreateAssetHandler _handler;

    public CreateAssetHandlerTests()
    {
        _handler = new CreateAssetHandler(_decoder.Object, Mock.Of<IAssetRepository>(MockBehavior.Strict));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1Logo")]
    [InlineData("Logo.png")]
    [InlineData("nested/Logo")]
    [InlineData("My Logo")]
    [InlineData("A1234567890123456789012345678901234567890123456789012345678901234")]
    public async Task HandleAsync_InvalidKey_RejectsBeforeDecoding(string key)
    {
        var error = await Assert.ThrowsAsync<AssetInputException>(() =>
            _handler.HandleAsync(Guid.NewGuid(), key, new byte[] { 1 }, TestContext.Current.CancellationToken));

        Assert.Equal(AssetInputError.Invalid, error.Error);
    }

    [Fact]
    public async Task HandleAsync_OversizedNormalizedImage_RejectsBeforeStorage()
    {
        _decoder.Setup(decoder => decoder.Decode(It.IsAny<ReadOnlyMemory<byte>>()))
            .Returns(new DecodedAsset(2048, 2048, "image/png", new byte[5 * 1024 * 1024 + 1]));

        var error = await Assert.ThrowsAsync<AssetInputException>(() =>
            _handler.HandleAsync(Guid.NewGuid(), "Logo", new byte[] { 1 }, TestContext.Current.CancellationToken));

        Assert.Equal(AssetInputError.TooLarge, error.Error);
    }
}
