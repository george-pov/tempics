using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using TP.Application.Assets;
using TP.Application.Parameters;
using TP.Application.Rendering;
using TP.Application.Storage;
using TP.Application.Templates;
using TP.Domain.Assets;
using TP.Domain.Images;
using TP.Domain.Templates;

namespace TP.Application.Images;

public sealed class CreateImageHandler(
    FindTemplateHandler findTemplate,
    IParameterRepository parameters,
    IAssetDecoder decoder,
    ImageResourceResolver resourceResolver,
    IAxamlRenderer renderer,
    IImageRepository repository,
    TimeProvider timeProvider,
    IBlobStore blobStore) : ICreateImageHandler
{
    private const int MaxExpandedLength = 1_048_576;

    public async Task<ImageSummary> HandleAsync(
        CreateImageCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        cancellationToken.ThrowIfCancellationRequested();

        var template = await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        var (axaml, resources) = await PrepareRenderAsync(template, command.Values, cancellationToken);
        var rendered = await renderer.RenderAsync(axaml, resources, cancellationToken);
        return await SaveImageAsync(template, rendered, cancellationToken);
    }

    private async Task<(byte[] Axaml, IReadOnlyDictionary<string, byte[]> Resources)> PrepareRenderAsync(
        Template template, IReadOnlyList<ParameterValue> values, CancellationToken cancellationToken)
    {
        var snapshot = await parameters.GetAsync(template.UserId, template.Id, cancellationToken);
        var bindings = snapshot.Parameters.Bind(values);
        var images = DecodeImages(bindings, cancellationToken);
        var axaml = Substitute(template.Axaml, bindings.Text);
        var resources = await resourceResolver.ResolveForGenerationAsync(
            template.UserId, template.Axaml, images, cancellationToken);
        return (Encoding.UTF8.GetBytes(axaml), resources);
    }

    private List<(string Name, byte[] Bytes)> DecodeImages(
        TemplateBindings bindings, CancellationToken cancellationToken)
    {
        var images = new List<(string, byte[])>();
        foreach (var (name, bytes) in bindings.Images)
        {
            cancellationToken.ThrowIfCancellationRequested();
            images.Add((name, decoder.Decode(bytes).ImageBytes.ToArray()));
        }

        return images;
    }

    private static string Substitute(string axaml, IReadOnlyDictionary<string, string> values)
    {
        if (values.Count == 0)
        {
            return axaml;
        }

        var replacements = values.ToDictionary(pair => $"[[{pair.Key}]]", pair => SecurityElement.Escape(pair.Value));
        var length = axaml.Length;
        return Regex.Replace(axaml, @"\[\[\w+\]\]", match =>
        {
            if (!replacements.TryGetValue(match.Value, out var text))
            {
                return match.Value;
            }

            text = EscapeLeadingBrace(axaml, match.Index, text);
            length += text.Length - match.Length;
            ValidateExpandedLength(length);
            return text;
        });
    }

    private static string EscapeLeadingBrace(string axaml, int index, string text)
    {
        // A leading brace in an AXAML attribute starts a markup extension.
        var startsAttribute = index > 0 && axaml[index - 1] is '"' or '\'';
        return startsAttribute && text.StartsWith('{') ? "{}" + text : text;
    }

    private static void ValidateExpandedLength(int length)
    {
        if (length > MaxExpandedLength)
        {
            throw new ImageInputException();
        }
    }

    private async Task<ImageSummary> SaveImageAsync(
        Template template, RenderImageResult rendered, CancellationToken cancellationToken)
    {
        var image = GeneratedImage.Create(template, Guid.NewGuid(), timeProvider.GetUtcNow());
        var summary = new ImageSummary(image.Id, image.Filename, image.CreatedUtc, image.TemplateName);
        var blobName = $"{image.UserId:D}/{image.Id:D}.png";
        await blobStore.UploadAsync(blobName, rendered.PngBytes, ImageContentTypes.Png, cancellationToken);
        await repository.CreateAsync(image.UserId, summary, blobName, cancellationToken);
        return summary;
    }
}
