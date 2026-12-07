namespace TP.Application.Images;

public interface IGetImageHandler
{
    Task<ImageContent?> HandleAsync(Guid userId, Guid imageId, CancellationToken cancellationToken);
}
