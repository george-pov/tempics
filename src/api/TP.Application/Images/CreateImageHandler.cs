using System.Security;
using System.Text;
using System.Text.RegularExpressions;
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
        ArgumentNullException.ThrowIfNull(blobStore);
        cancellationToken.ThrowIfCancellationRequested();

        var template = await findTemplate.RequireAsync(command.UserId, command.TemplateId, cancellationToken);
        var definitions = await parameters.ListAsync(template.UserId, template.Id, cancellationToken);
        var replacements = GetReplacements(definitions, command.Values);
        var axaml = Encoding.UTF8.GetBytes(Substitute(template.Axaml, replacements));
        var rendered = await renderer.RenderAsync(axaml, cancellationToken);
        var image = GeneratedImage.Create(template, Guid.NewGuid(), timeProvider.GetUtcNow());
        var summary = new ImageSummary(image.Id, image.Filename, image.CreatedUtc, image.TemplateName);

        var blobName = $"{image.UserId:D}/{image.Id:D}.png";
        await blobStore.UploadAsync(blobName, rendered.PngBytes, ImageContentTypes.Png, cancellationToken);
        await repository.CreateAsync(image.UserId, summary, blobName, cancellationToken);
        return summary;
    }

    private static Dictionary<string, string> GetReplacements(
        IReadOnlyList<TemplateParameter> definitions, IReadOnlyList<ParameterValue> values)
    {
        if (definitions.Count != values.Count)
        {
            throw new ImageInputException();
        }

        var names = definitions.ToDictionary(parameter => parameter.Id, parameter => parameter.Name);
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in values)
        {
            if (string.IsNullOrWhiteSpace(item.Value) || !names.Remove(item.ParameterId, out var name))
            {
                throw new ImageInputException();
            }

            replacements[$"[[{name}]]"] = SecurityElement.Escape(item.Value);
        }

        return replacements;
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
}
