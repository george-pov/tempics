using TP.Application.Storage;

namespace TP.Application.Images;

public sealed class DeleteImageHandler(IImageRepository repository, IBlobStore blobStore)
{
    public async Task<bool> HandleAsync(Guid userId, Guid imageId, CancellationToken cancellationToken)
    {
        var file = await repository.FindFileAsync(userId, imageId, cancellationToken);
        if (file is null)
        {
            return false;
        }

        await blobStore.DeleteIfExistsAsync(file.BlobName, cancellationToken);
        await repository.DeleteAsync(userId, imageId, cancellationToken);
        return true;
    }
}
