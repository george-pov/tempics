using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Moq;
using Xunit;

namespace TP.BlobStorage.Test;

public sealed class AzureBlobStoreTests
{
    private readonly Mock<BlobContainerClient> _container;
    private readonly Mock<BlobClient> _blob;
    private readonly AzureBlobStore _store;

    public AzureBlobStoreTests()
    {
        _container = new Mock<BlobContainerClient>(MockBehavior.Strict);
        _blob = new Mock<BlobClient>(MockBehavior.Strict);
        _store = new AzureBlobStore(_container.Object);
    }

    [Fact]
    public async Task UploadAsync_Content_UploadsWithSuppliedType()
    {
        const string blobName = "documents/report.pdf";
        const string contentType = "application/pdf";
        byte[] content = [1, 2, 3];
        var token = TestContext.Current.CancellationToken;
        _container.Setup(container => container.GetBlobClient(blobName)).Returns(_blob.Object);
        _blob.Setup(blob => blob.UploadAsync(
                It.Is<BinaryData>(data => data.ToArray().SequenceEqual(content)),
                It.Is<BlobUploadOptions>(options =>
                    options.HttpHeaders.ContentType == contentType && options.Conditions.IfNoneMatch == ETag.All),
                token))
            .ReturnsAsync(Mock.Of<Response<BlobContentInfo>>());

        await _store.UploadAsync(blobName, content, contentType, token);

        _blob.VerifyAll();
    }
}
