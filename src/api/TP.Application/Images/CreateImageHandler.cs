using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using TP.Application.Assets;
using TP.Application.Parameters;
using TP.Application.Rendering;
using TP.Application.Storage;
using TP.Application.Templates;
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
        var definitions = await parameters.ListAsync(template.UserId, template.Id, cancellationToken);
        var bindings = BindParameters(definitions, values, cancellationToken);
        var axaml = Substitute(template.Axaml, bindings.Replacements);
        var resources = await resourceResolver.BuildResourcesAsync(
            template.UserId, template.Axaml, bindings.ImageParameters, cancellationToken);
        return (Encoding.UTF8.GetBytes(axaml), resources);
    }

    private TemplateBindings BindParameters(
        IReadOnlyList<TemplateParameter> definitions, IReadOnlyList<ParameterValue> values,
        CancellationToken cancellationToken)
    {
        if (definitions.Count != values.Count)
        {
            throw new ImageInputException();
        }

        var remaining = definitions.ToDictionary(parameter => parameter.Id);
        var bindings = new TemplateBindings();
        foreach (var value in values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var parameter = TakeParameter(remaining, value.ParameterId);
            ApplyParameter(parameter, value, bindings);
        }

        return bindings;
    }

    private static TemplateParameter TakeParameter(
        Dictionary<Guid, TemplateParameter> remaining, Guid parameterId)
    {
        if (!remaining.Remove(parameterId, out var parameter))
        {
            throw new ImageInputException();
        }

        return parameter;
    }

    private void ApplyParameter(TemplateParameter parameter, ParameterValue value, TemplateBindings bindings)
    {
        switch (parameter.ParameterType)
        {
            case ParameterType.Text:
                bindings.Replacements[$"[[{parameter.Name}]]"] = GetEscapedText(value);
                break;
            case ParameterType.Image:
                bindings.ImageParameters.Add((parameter.Name, DecodeImage(value)));
                break;
            default:
                throw new ImageInputException();
        }
    }

    private static string GetEscapedText(ParameterValue value)
    {
        if (!value.ImageBytes.IsEmpty || string.IsNullOrWhiteSpace(value.Value))
        {
            throw new ImageInputException();
        }

        return SecurityElement.Escape(value.Value);
    }

    private byte[] DecodeImage(ParameterValue value)
    {
        if (value.Value is not null || value.ImageBytes.IsEmpty)
        {
            throw new ImageInputException();
        }

        return decoder.Decode(value.ImageBytes).ImageBytes.ToArray();
    }

    private static string Substitute(string axaml, IReadOnlyDictionary<string, string> replacements)
    {
        if (replacements.Count == 0)
        {
            return axaml;
        }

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

    private sealed class TemplateBindings
    {
        public Dictionary<string, string> Replacements { get; } = new(StringComparer.Ordinal);
        public List<(string Name, byte[] Bytes)> ImageParameters { get; } = [];
    }
}
