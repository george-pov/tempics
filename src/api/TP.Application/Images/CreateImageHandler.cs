using System.Text;
using TP.Application.Rendering;
using TP.Application.Storage;
using TP.Application.Templates;
using TP.Domain.Images;
using TP.Domain.Templates;

namespace TP.Application.Images;

public sealed class CreateImageHandler(
    FindTemplateHandler findTemplate,
    IAxamlRenderer renderer,
    IImageRepository repository,
    TimeProvider timeProvider,
    IBlobStore blobStore) : ICreateImageHandler
{
    public async Task<ImageSummary> HandleAsync(
        CreateImageCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(blobStore);
        cancellationToken.ThrowIfCancellationRequested();

        var template = await GetTemplateAsync(command, cancellationToken);
        var axaml = Encoding.UTF8.GetBytes(template.Axaml);
        var rendered = await renderer.RenderAsync(axaml, cancellationToken);
        var image = GeneratedImage.Create(template, Guid.NewGuid(), timeProvider.GetUtcNow());
        var summary = new ImageSummary(image.Id, image.Filename, image.CreatedUtc, image.TemplateName);

        var blobName = $"{image.UserId:D}/{image.Id:D}.png";
        await blobStore.UploadAsync(blobName, rendered.PngBytes, ImageContentTypes.Png, cancellationToken);
        await repository.CreateAsync(image.UserId, summary, blobName, cancellationToken);
        return summary;
    }

    private async Task<Template> GetTemplateAsync(
        CreateImageCommand command, CancellationToken cancellationToken)
    {
        var query = new FindTemplateQuery(command.UserId, command.TemplateId);
        return await findTemplate.HandleAsync(query, cancellationToken)
            ?? throw new TemplateNotFoundException();
    }
}
