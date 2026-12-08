namespace TP.Application.Images;

public interface IListImagesHandler
{
    Task<IReadOnlyList<ImageSummary>> HandleAsync(Guid userId, CancellationToken cancellationToken);
}
