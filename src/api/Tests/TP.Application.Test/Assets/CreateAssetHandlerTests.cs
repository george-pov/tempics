using Moq;
using TP.Application.Assets;
using TP.Domain.Assets;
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
    [InlineData(0)]
    [InlineData(5 * 1024 * 1024 + 1)]
    public async Task HandleAsync_InvalidSize_RejectsBeforeDecoding(int size)
    {
        await Assert.ThrowsAsync<AssetInputException>(() => _handler.HandleAsync(
            Guid.NewGuid(), AssetKey.Parse("Logo"), new byte[size], TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task HandleAsync_OversizedNormalizedImage_RejectsBeforeStorage()
    {
        _decoder.Setup(decoder => decoder.Decode(It.IsAny<ReadOnlyMemory<byte>>()))
            .Returns(new DecodedAsset(2048, 2048, "image/png", new byte[5 * 1024 * 1024 + 1]));

        var error = await Assert.ThrowsAsync<AssetInputException>(() => _handler.HandleAsync(
            Guid.NewGuid(), AssetKey.Parse("Logo"), new byte[] { 1 }, TestContext.Current.CancellationToken));

        Assert.Equal(AssetInputError.TooLarge, error.Error);
    }
}
