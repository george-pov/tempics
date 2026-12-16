using System.Text;
using TP.Application.Assets;

namespace TP.Application.Rendering;

public sealed class RenderPreviewHandler(
    AssetResolver assetResolver,
    IAxamlRenderer renderer)
{
    public const int MaxTemplateLength = 2_048;

    public async Task<RenderImageResult> HandleAsync(
        RenderPreviewQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();

        var template = RequireTemplate(query.Template);
        var assets = await assetResolver.ResolveAsync(query.UserId, template, cancellationToken);
        var result = await renderer.RenderAsync(Encoding.UTF8.GetBytes(template), assets, cancellationToken);
        if (result?.PngBytes is not { Length: > 0 })
        {
            throw new RenderImageException();
        }

        return result;
    }

    private static string RequireTemplate(string? template)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            throw new PreviewInputException(PreviewInputError.Invalid);
        }

        if (template.Length > MaxTemplateLength)
        {
            throw new PreviewInputException(PreviewInputError.TooLarge);
        }

        return template;
    }
}
