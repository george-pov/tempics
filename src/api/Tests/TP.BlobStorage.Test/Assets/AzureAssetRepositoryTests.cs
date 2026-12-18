using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Moq;
using TP.Application.Assets;
using TP.BlobStorage.Assets;
using TP.Domain.Assets;
using Xunit;

namespace TP.BlobStorage.Test.Assets;

public sealed class AzureAssetRepositoryTests
{
    private readonly Guid _owner = Guid.NewGuid();
    private readonly AssetKey _key = AssetKey.Parse("Logo");
    private readonly Mock<BlobContainerClient> _container = new(MockBehavior.Strict);
    private readonly Mock<BlobClient> _blob = new(MockBehavior.Strict);
    private readonly AzureAssetRepository _repository;

    public AzureAssetRepositoryTests()
    {
        _repository = new AzureAssetRepository(_container.Object);
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    [InlineData("image/webp")]
    [InlineData("image/bmp")]
    public async Task CreateAsync_ValidAsset_WritesFormatAndDimensions(string contentType)
    {
        var token = TestContext.Current.CancellationToken;
        byte[] imageBytes = [1, 2, 3];
        var image = new DecodedAsset(320, 160, contentType, imageBytes);
        _container.Setup(client => client.GetBlobClient($"{_owner:D}/Logo_1")).Returns(_blob.Object);
        _blob.Setup(blob => blob.UploadAsync(
                It.Is<BinaryData>(data => data.ToArray().SequenceEqual(imageBytes)),
                It.Is<BlobUploadOptions>(options =>
                    options.Conditions.IfNoneMatch == ETag.All &&
                    options.HttpHeaders.ContentType == contentType &&
                    options.Metadata["width"] == "320" && options.Metadata["height"] == "160"),
                token))
            .ReturnsAsync(Mock.Of<Response<BlobContentInfo>>());

        await _repository.CreateAsync(_owner, AssetKey.Parse("Logo_1"), image, token);

        _blob.VerifyAll();
    }

    [Theory]
    [InlineData(409, "BlobAlreadyExists")]
    [InlineData(412, "ConditionNotMet")]
    public async Task CreateAsync_DuplicateKey_ThrowsAssetExists(int status, string code)
    {
        var token = TestContext.Current.CancellationToken;
        var image = new DecodedAsset(32, 16, "image/webp", new byte[] { 1 });
        _container.Setup(client => client.GetBlobClient($"{_owner:D}/Logo")).Returns(_blob.Object);
        _blob.Setup(blob => blob.UploadAsync(It.IsAny<BinaryData>(), It.IsAny<BlobUploadOptions>(), token))
            .ThrowsAsync(new RequestFailedException(status, "Conflict", code, null));

        await Assert.ThrowsAsync<AssetExistsException>(() =>
            _repository.CreateAsync(_owner, _key, image, token));
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    [InlineData("image/webp")]
    [InlineData("image/bmp")]
    public async Task FindAsync_OwnedKey_ReturnsStoredBytes(string contentType)
    {
        byte[] bytes = [1, 2, 3];
        using var stream = new MemoryStream(bytes);
        SetupDownload(stream, bytes.Length, contentType);

        var result = await _repository.FindAsync(_owner, _key, TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(bytes, result.ImageBytes);
        Assert.Equal(contentType, result.ContentType);
    }

    [Fact]
    public async Task DeleteAsync_OwnedKey_DeletesOnlyOwnersBlob()
    {
        var token = TestContext.Current.CancellationToken;
        _container.Setup(client => client.GetBlobClient($"{_owner:D}/Logo")).Returns(_blob.Object);
        _blob.Setup(blob => blob.DeleteAsync(DeleteSnapshotsOption.None, null, token))
            .ReturnsAsync(Mock.Of<Response>());

        Assert.True(await _repository.DeleteAsync(_owner, _key, token));
        _blob.Verify(blob => blob.DeleteAsync(DeleteSnapshotsOption.None, null, token), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_MissingBlob_ReturnsFalse()
    {
        var token = TestContext.Current.CancellationToken;
        _container.Setup(client => client.GetBlobClient($"{_owner:D}/Logo")).Returns(_blob.Object);
        _blob.Setup(blob => blob.DeleteAsync(DeleteSnapshotsOption.None, null, token))
            .ThrowsAsync(new RequestFailedException(404, "Missing", "BlobNotFound", null));

        Assert.False(await _repository.DeleteAsync(_owner, _key, token));
    }

    [Fact]
    public async Task DeleteAsync_MissingContainer_ThrowsAssetUnavailable()
    {
        var token = TestContext.Current.CancellationToken;
        _container.Setup(client => client.GetBlobClient($"{_owner:D}/Logo")).Returns(_blob.Object);
        _blob.Setup(blob => blob.DeleteAsync(DeleteSnapshotsOption.None, null, token))
            .ThrowsAsync(new RequestFailedException(404, "Missing", "ContainerNotFound", null));

        await Assert.ThrowsAsync<AssetUnavailableException>(() => _repository.DeleteAsync(_owner, _key, token));
    }

    [Fact]
    public async Task FindAsync_SameKey_UsesSeparateOwnerPaths()
    {
        var other = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        SetupRead().ThrowsAsync(new RequestFailedException(404, "Missing", "BlobNotFound", null));
        _container.Setup(client => client.GetBlobClient($"{other:D}/Logo")).Returns(_blob.Object);

        await _repository.FindAsync(_owner, _key, token);
        await _repository.FindAsync(other, _key, token);

        _container.Verify(client => client.GetBlobClient($"{_owner:D}/Logo"), Times.Once);
        _container.Verify(client => client.GetBlobClient($"{other:D}/Logo"), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5 * 1024 * 1024 + 1)]
    public async Task FindAsync_InvalidSize_RejectsBeforeReading(long length)
    {
        SetupDownload(Stream.Null, length);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            _repository.FindAsync(_owner, _key, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FindAsync_TruncatedStream_ThrowsAssetUnavailable()
    {
        SetupDownload(Stream.Null, 10);

        await Assert.ThrowsAsync<AssetUnavailableException>(() =>
            _repository.FindAsync(_owner, _key, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FindAsync_MissingBlob_ReturnsNull()
    {
        SetupRead().ThrowsAsync(new RequestFailedException(404, "Missing", "BlobNotFound", null));

        Assert.Null(await _repository.FindAsync(_owner, _key, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FindAsync_MissingContainer_ThrowsAssetUnavailable()
    {
        SetupRead().ThrowsAsync(new RequestFailedException(404, "Missing", "ContainerNotFound", null));

        await Assert.ThrowsAsync<AssetUnavailableException>(() =>
            _repository.FindAsync(_owner, _key, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FindAsync_InvalidScope_RejectsBeforeStorage()
    {
        var token = TestContext.Current.CancellationToken;
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _repository.FindAsync(Guid.Empty, _key, token));
    }

    private Moq.Language.Flow.ISetup<BlobClient, Task<Response<BlobDownloadStreamingResult>>> SetupRead()
    {
        _container.Setup(client => client.GetBlobClient($"{_owner:D}/Logo")).Returns(_blob.Object);
        return _blob.Setup(blob => blob.DownloadStreamingAsync(
            It.IsAny<BlobDownloadOptions>(), TestContext.Current.CancellationToken));
    }

    private void SetupDownload(Stream stream, long length, string contentType = "image/png")
    {
        var details = BlobsModelFactory.BlobDownloadDetails(contentLength: length, contentType: contentType);
        var result = BlobsModelFactory.BlobDownloadStreamingResult(stream, details);
        SetupRead().ReturnsAsync(Response.FromValue(result, Mock.Of<Response>()));
    }

    [Fact]
    public async Task ListAsync_StorageFailure_ThrowsAssetUnavailable()
    {
        var token = TestContext.Current.CancellationToken;
        _container.Setup(client => client.GetBlobsAsync(It.IsAny<GetBlobsOptions>(), token))
            .Throws(new RequestFailedException(503, "Storage unavailable"));

        await Assert.ThrowsAsync<AssetUnavailableException>(() => _repository.ListAsync(_owner, token));
    }

    [Fact]
    public async Task ListAsync_EmptyOwner_RejectsBeforeStorage()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _repository.ListAsync(Guid.Empty, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ListAsync_MultiplePages_ReadsOwnerMetadataOnly()
    {
        var token = TestContext.Current.CancellationToken;
        var prefix = $"{_owner:D}/";
        var first = BlobsModelFactory.BlobItem(name: prefix + "Logo",
            metadata: new Dictionary<string, string> { ["width"] = "320", ["height"] = "160" });
        var second = BlobsModelFactory.BlobItem(name: prefix + "logo",
            metadata: new Dictionary<string, string> { ["width"] = "64", ["height"] = "48" });
        var pages = AsyncPageable<BlobItem>.FromPages([
            Page<BlobItem>.FromValues([first], "next", Mock.Of<Response>()),
            Page<BlobItem>.FromValues([second], null, Mock.Of<Response>())
        ]);
        _container.Setup(client => client.GetBlobsAsync(
                It.Is<GetBlobsOptions>(options => options.Prefix == prefix && options.Traits == BlobTraits.Metadata),
                token))
            .Returns(pages);

        var assets = await _repository.ListAsync(_owner, token);

        Assert.Equal([new AssetSummary("Logo", 320, 160), new AssetSummary("logo", 64, 48)], assets);
    }
}
