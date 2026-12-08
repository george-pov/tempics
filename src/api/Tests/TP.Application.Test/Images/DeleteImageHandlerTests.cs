using Moq;
using TP.Application.Images;
using TP.Application.Storage;
using Xunit;

namespace TP.Application.Test.Images;

public sealed class DeleteImageHandlerTests
{
    private readonly Mock<IImageRepository> _repository = new(MockBehavior.Strict);
    private readonly Mock<IBlobStore> _blobs = new(MockBehavior.Strict);
    private readonly DeleteImageHandler _handler;

    public DeleteImageHandlerTests() => _handler = new(_repository.Object, _blobs.Object);

    [Fact]
    public async Task HandleAsync_OwnedImage_DeletesBlobBeforeRow()
    {
        var owner = Guid.NewGuid();
        var id = Guid.NewGuid();
        var file = new ImageFile("image.png", "private/blob.png");
        var token = TestContext.Current.CancellationToken;
        var sequence = new MockSequence();
        _repository.InSequence(sequence).Setup(repo => repo.FindFileAsync(owner, id, token)).ReturnsAsync(file);
        _blobs.InSequence(sequence).Setup(blobs => blobs.DeleteIfExistsAsync(file.BlobName, token))
            .Returns(Task.CompletedTask);
        _repository.InSequence(sequence).Setup(repo => repo.DeleteAsync(owner, id, token))
            .Returns(Task.CompletedTask);

        Assert.True(await _handler.HandleAsync(owner, id, token));
        _blobs.Verify(blobs => blobs.DeleteIfExistsAsync(file.BlobName, token), Times.Once);
        _repository.Verify(repo => repo.DeleteAsync(owner, id, token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_NoOwnedRow_LeavesStorageUntouched()
    {
        var owner = Guid.NewGuid();
        var id = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        _repository.Setup(repo => repo.FindFileAsync(owner, id, token)).ReturnsAsync((ImageFile?)null);

        Assert.False(await _handler.HandleAsync(owner, id, token));
        _blobs.VerifyNoOtherCalls();
        _repository.Verify(repo => repo.DeleteAsync(owner, id, token), Times.Never);
    }
}
