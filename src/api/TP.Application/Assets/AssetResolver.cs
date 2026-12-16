using System.Xml;
using TP.Application.Rendering;
using TP.Domain;

namespace TP.Application.Assets;

public sealed class AssetResolver(IAssetRepository repository)
{
    public const string AssetPrefix = "Asset_";
    private const string AvaloniaNamespace = "https://github.com/avaloniaui";
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
    private const string ReferencePrefix = "{DynamicResource " + AssetPrefix;
    private const int MaxAssets = 4;

    public async Task<IReadOnlyDictionary<string, byte[]>> ResolveAsync(
        Guid userId, string axaml, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        cancellationToken.ThrowIfCancellationRequested();

        var assets = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var key in ExtractKeys(axaml))
        {
            var asset = await repository.FindAsync(userId, key, cancellationToken)
                ?? throw new AssetReferenceException();
            assets[key] = asset.ImageBytes;
        }

        return assets;
    }

    private static HashSet<string> ExtractKeys(string axaml)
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
        var localKey = reader.GetAttribute("Key", XamlNamespace);
        if (localKey?.Trim().StartsWith(AssetPrefix, StringComparison.Ordinal) == true)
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

        if (!source.StartsWith(ReferencePrefix, StringComparison.Ordinal) || !source.EndsWith('}'))
        {
            throw new AssetReferenceException();
        }

        var key = source[ReferencePrefix.Length..^1];
        if (!NameValidator.TryParse(key, out var normalized) || key != normalized)
        {
            throw new AssetReferenceException();
        }

        return key;
    }
}
