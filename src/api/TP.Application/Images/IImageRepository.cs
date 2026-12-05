namespace TP.Application.Images;

public interface IImageRepository
{
    Task<IReadOnlyList<ImageSummary>> ListAsync(Guid userId, CancellationToken cancellationToken);
}
