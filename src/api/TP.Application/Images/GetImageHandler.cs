using TP.Application.Storage;

namespace TP.Application.Images;

public sealed class GetImageHandler(IImageRepository repository, IBlobStore blobStore) : IGetImageHandler
{
    public async Task<ImageContent?> HandleAsync(
        Guid userId, Guid imageId, CancellationToken cancellationToken)
    {
        var file = await repository.FindFileAsync(userId, imageId, cancellationToken);
        if (file is null)
        {
            return null;
        }

        var png = await blobStore.DownloadAsync(file.BlobName, cancellationToken);
        return png is null ? null : new ImageContent(file.Filename, png);
    }
}
