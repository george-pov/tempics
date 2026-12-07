using Moq;
using TP.Application.Images;
using TP.Application.Storage;
using Xunit;

namespace TP.Application.Test.Images;

public sealed class GetImageHandlerTests
{
    private readonly Mock<IImageRepository> _repository = new(MockBehavior.Strict);
    private readonly Mock<IBlobStore> _blobs = new(MockBehavior.Strict);
    private readonly GetImageHandler _handler;

    public GetImageHandlerTests() => _handler = new(_repository.Object, _blobs.Object);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_OwnedFile_ReturnsStoredContentWhenAvailable(bool exists)
    {
        var owner = Guid.NewGuid();
        var id = Guid.NewGuid();
        var file = new ImageFile("image.png", "private/blob.png");
        byte[]? png = exists ? [1, 2, 3] : null;
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(repository => repository.FindFileAsync(owner, id, token)).ReturnsAsync(file);
        _blobs.Setup(blobs => blobs.DownloadAsync(file.BlobName, token)).ReturnsAsync(png);

        var result = await _handler.HandleAsync(owner, id, token);

        Assert.Equal(png is null ? null : new ImageContent(file.Filename, png), result);
    }

    [Fact]
    public async Task HandleAsync_NoOwnedRow_DoesNotReadBlob()
    {
        var owner = Guid.NewGuid();
        var id = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(repository => repository.FindFileAsync(owner, id, token)).ReturnsAsync((ImageFile?)null);

        Assert.Null(await _handler.HandleAsync(owner, id, token));
        _blobs.VerifyNoOtherCalls();
    }
}
