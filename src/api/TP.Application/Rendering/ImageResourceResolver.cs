using System.Xml;
using TP.Application.Assets;
using TP.Domain.Assets;
using TP.Domain.Templates;

namespace TP.Application.Rendering;

public sealed class ImageResourceResolver(IAssetRepository repository)
{
    private const string AssetPrefix = "Asset_";
    private const string ParameterPrefix = "Parameter_";
    private const string AvaloniaNamespace = "https://github.com/avaloniaui";
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
    private const string AssetReferencePrefix = "{DynamicResource " + AssetPrefix;
    private const string ParameterReferencePrefix = "{DynamicResource " + ParameterPrefix;

    public async Task<IReadOnlyDictionary<string, byte[]>> ResolveForPreviewAsync(
        Guid userId, string axaml, CancellationToken cancellationToken)
    {
        var references = ReadReferences(axaml, cancellationToken);
        var resources = await LoadAssetsAsync(userId, references.AssetKeys, cancellationToken);
        byte[]? placeholder = null;
        foreach (var name in references.ImageParameters)
        {
            placeholder ??= await LoadPlaceholderAsync(cancellationToken);
            resources[ParameterPrefix + name] = placeholder;
        }

        return resources;
    }

    private static async Task<byte[]> LoadPlaceholderAsync(CancellationToken cancellationToken)
    {
        var type = typeof(ImageResourceResolver);
        using var stream = type.Assembly.GetManifestResourceStream(type, "ImagePlaceholder.png")
            ?? throw new RenderImageException();
        var bytes = new byte[stream.Length];
        await stream.ReadExactlyAsync(bytes, cancellationToken);
        return bytes;
    }

    public async Task<IReadOnlyDictionary<string, byte[]>> ResolveForGenerationAsync(
        Guid userId, string axaml, IReadOnlyList<(string Name, byte[] Bytes)> imageParameters,
        CancellationToken cancellationToken)
    {
        var references = ReadReferences(axaml, cancellationToken);
        var resources = await LoadAssetsAsync(userId, references.AssetKeys, cancellationToken);
        foreach (var (name, bytes) in imageParameters)
        {
            resources[ParameterPrefix + name] = bytes;
        }

        return resources;
    }

    private static TemplateReferences ReadReferences(string axaml, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var references = new TemplateReferences();
        using var reader = CreateReader(axaml);

        try
        {
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element && ReadImageSource(reader) is string source)
                {
                    AddReference(source, references);
                }
            }
        }
        catch (XmlException)
        {
            throw new RenderImageException();
        }

        return references;
    }

    private static XmlReader CreateReader(string axaml)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            CloseInput = true
        };
        return XmlReader.Create(new StringReader(axaml), settings);
    }

    private static string? ReadImageSource(XmlReader reader)
    {
        var localKey = reader.GetAttribute("Key", XamlNamespace)?.Trim();
        if (localKey?.StartsWith(AssetPrefix, StringComparison.Ordinal) == true ||
            localKey?.StartsWith(ParameterPrefix, StringComparison.Ordinal) == true)
        {
            throw new AssetReferenceException();
        }

        if (reader.LocalName != "Image" || reader.NamespaceURI != AvaloniaNamespace)
        {
            return null;
        }

        return reader.GetAttribute("Source");
    }

    private static void AddReference(string source, TemplateReferences references)
    {
        TemplateReferences.ValidateImageSource(source);

        if (source.StartsWith(AssetPrefix, StringComparison.Ordinal) ||
            source.Contains(" " + AssetPrefix, StringComparison.Ordinal))
        {
            var key = ReadReferenceName(source, AssetReferencePrefix) ?? throw new AssetReferenceException();
            references.AddAsset(key);
        }
        else if (ReadReferenceName(source, ParameterReferencePrefix) is string name)
        {
            references.AddImageParameter(name);
        }
    }

    private static string? ReadReferenceName(string source, string prefix) =>
        source.StartsWith(prefix, StringComparison.Ordinal) && source.EndsWith('}') ? source[prefix.Length..^1] : null;

    private async Task<Dictionary<string, byte[]>> LoadAssetsAsync(
        Guid userId, IReadOnlySet<AssetKey> keys, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        var resources = new Dictionary<string, byte[]>();
        foreach (var key in keys)
        {
            var asset = await repository.FindAsync(userId, key, cancellationToken)
                ?? throw new AssetReferenceException();
            resources[AssetPrefix + key.Value] = asset.ImageBytes;
        }

        return resources;
    }
}
