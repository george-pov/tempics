using System.Text;
using TP.Domain.Templates;

namespace TP.Application.Rendering;

public sealed class RenderPreviewHandler(
    ImageResourceResolver resourceResolver,
    IAxamlRenderer renderer)
{
    public async Task<RenderImageResult> HandleAsync(
        RenderPreviewQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();

        var markup = ParseMarkup(query.Template);
        var resources = await resourceResolver.ResolveForPreviewAsync(query.UserId, markup.Value, cancellationToken);
        var result = await renderer.RenderAsync(Encoding.UTF8.GetBytes(markup.Value), resources, cancellationToken);
        if (result?.PngBytes is not { Length: > 0 })
        {
            throw new RenderImageException();
        }

        return result;
    }

    private static TemplateMarkup ParseMarkup(string? axaml)
    {
        try
        {
            return TemplateMarkup.Parse(axaml);
        }
        catch (TemplateFieldException exception)
        {
            throw new PreviewInputException(exception.Error == TemplateFieldError.TemplateTooLarge
                ? PreviewInputError.TooLarge
                : PreviewInputError.Invalid);
        }
    }
}
