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

        var axaml = Template.ValidateAxaml(query.Template);
        var resources = await resourceResolver.ResolveForPreviewAsync(query.UserId, axaml, cancellationToken);
        var result = await renderer.RenderAsync(Encoding.UTF8.GetBytes(axaml), resources, cancellationToken);
        if (result?.PngBytes is not { Length: > 0 })
        {
            throw new RenderImageException();
        }

        return result;
    }
}
