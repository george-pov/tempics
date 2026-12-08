namespace TP.Application.Storage;

public interface IBlobStore
{
    Task UploadAsync(
        string blobName, ReadOnlyMemory<byte> content, string contentType, CancellationToken cancellationToken);

    Task<byte[]?> DownloadAsync(string blobName, CancellationToken cancellationToken);

    Task DeleteIfExistsAsync(string blobName, CancellationToken cancellationToken);
}
