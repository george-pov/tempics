using System.Text;
using TP.Application.Rendering;
using TP.Application.Storage;
using TP.Application.Templates;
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
        var axaml = Encoding.UTF8.GetBytes(template.Template);
        var rendered = await renderer.RenderAsync(axaml, cancellationToken);
        var summary = CreateSummary(template.Name);

        var blobName = $"{command.UserId:D}/{summary.Id:D}.png";
        await blobStore.UploadAsync(blobName, rendered.PngBytes, ImageContentTypes.Png, cancellationToken);
        await repository.CreateAsync(command.UserId, summary, blobName, cancellationToken);
        return summary;
    }

    private async Task<ImageTemplate> GetTemplateAsync(
        CreateImageCommand command, CancellationToken cancellationToken)
    {
        var query = new FindTemplateQuery(command.UserId, command.TemplateId);
        return await findTemplate.HandleAsync(query, cancellationToken)
            ?? throw new TemplateNotFoundException();
    }

    private ImageSummary CreateSummary(string templateName)
    {
        var id = Guid.NewGuid();
        var createdUtc = timeProvider.GetUtcNow();
        var filename = CreateFilename(templateName, id, createdUtc);
        return new ImageSummary(id, filename, createdUtc, templateName);
    }

    private static string CreateFilename(string templateName, Guid id, DateTimeOffset createdUtc)
    {
        var prefix = templateName.Replace(' ', '-');
        return FormattableString.Invariant($"{prefix}-{id:D}-{createdUtc:yyyyMMdd'T'HHmmssfff'Z'}.png");
    }
}
