namespace TP.Application.Images;

public interface ICreateImageHandler
{
    Task<ImageSummary> HandleAsync(CreateImageCommand command, CancellationToken cancellationToken);
}
