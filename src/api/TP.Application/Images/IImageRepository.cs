namespace TP.Application.Images;

public interface IImageRepository
{
    Task CreateAsync(
        Guid userId, ImageSummary image, string blobName, CancellationToken cancellationToken);

    Task<IReadOnlyList<ImageSummary>> ListAsync(Guid userId, CancellationToken cancellationToken);

    Task<ImageFile?> FindFileAsync(Guid userId, Guid imageId, CancellationToken cancellationToken);

    Task DeleteAsync(Guid userId, Guid imageId, CancellationToken cancellationToken);
}
