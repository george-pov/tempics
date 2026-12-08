using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using TP.Application.Storage;

namespace TP.BlobStorage;

public sealed class AzureBlobStore(BlobContainerClient container) : IBlobStore
{
    public Task UploadAsync(
        string blobName, ReadOnlyMemory<byte> content, string contentType, CancellationToken cancellationToken)
    {
        var blob = container.GetBlobClient(blobName);
        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
            Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All }
        };

        return blob.UploadAsync(BinaryData.FromBytes(content), options, cancellationToken);
    }

    public async Task<byte[]?> DownloadAsync(string blobName, CancellationToken cancellationToken)
    {
        var blob = container.GetBlobClient(blobName);
        try
        {
            var response = await blob.DownloadContentAsync(cancellationToken);
            return response.Value.Content.ToArray();
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public Task DeleteIfExistsAsync(string blobName, CancellationToken cancellationToken) =>
        container.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
}
