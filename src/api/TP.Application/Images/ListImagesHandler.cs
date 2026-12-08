namespace TP.Application.Images;

public sealed class ListImagesHandler(IImageRepository repository) : IListImagesHandler
{
    public Task<IReadOnlyList<ImageSummary>> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        repository.ListAsync(userId, cancellationToken);
}
