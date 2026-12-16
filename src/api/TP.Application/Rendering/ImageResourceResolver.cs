using System.Xml;
using TP.Application.Assets;
using TP.Domain;

namespace TP.Application.Rendering;

public sealed class ImageResourceResolver(IAssetRepository repository)
{
    private const string AssetPrefix = "Asset_";
    private const string ParameterPrefix = "Parameter_";
    private const string AvaloniaNamespace = "https://github.com/avaloniaui";
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
    private const string AssetReferencePrefix = "{DynamicResource " + AssetPrefix;
    private const int MaxAssets = 4;

    public async Task<IReadOnlyDictionary<string, byte[]>> BuildResourcesAsync(
        Guid userId, string axaml, IReadOnlyList<(string Name, byte[] Bytes)> imageParameters,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        cancellationToken.ThrowIfCancellationRequested();

        var resources = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var (name, bytes) in imageParameters)
        {
            resources[ParameterPrefix + name] = bytes;
        }

        foreach (var key in ExtractAssetKeys(axaml))
        {
            var asset = await repository.FindAsync(userId, key, cancellationToken)
                ?? throw new AssetReferenceException();
            resources[AssetPrefix + key] = asset.ImageBytes;
        }

        return resources;
    }

    private static HashSet<string> ExtractAssetKeys(string axaml)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        using var reader = CreateReader(axaml);

        try
        {
            while (reader.Read())
            {
                if (reader.NodeType != XmlNodeType.Element || ReadAssetKey(reader) is not string key)
                {
                    continue;
                }

                keys.Add(key);
                if (keys.Count > MaxAssets)
                {
                    throw new AssetReferenceException();
                }
            }
        }
        catch (XmlException)
        {
            throw new RenderImageException();
        }

        return keys;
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

    private static string? ReadAssetKey(XmlReader reader)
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

        var source = reader.GetAttribute("Source");
        return source is null ? null : ParseAssetKey(source);
    }

    private static string? ParseAssetKey(string source)
    {
        if (source.Contains("[[", StringComparison.Ordinal))
        {
            throw new AssetReferenceException();
        }

        if (!source.StartsWith(AssetPrefix, StringComparison.Ordinal) &&
            !source.Contains(" " + AssetPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        if (!source.StartsWith(AssetReferencePrefix, StringComparison.Ordinal) || !source.EndsWith('}'))
        {
            throw new AssetReferenceException();
        }

        var key = source[AssetReferencePrefix.Length..^1];
        if (!NameValidator.TryParse(key, out var normalized) || key != normalized)
        {
            throw new AssetReferenceException();
        }

        return key;
    }
}
