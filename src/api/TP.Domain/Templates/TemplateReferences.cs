using TP.Domain.Assets;

namespace TP.Domain.Templates;

public sealed class TemplateReferences
{
    private const int MaxAssets = 4;
    private readonly HashSet<AssetKey> _assetKeys = [];
    private readonly HashSet<string> _imageParameters = new(StringComparer.Ordinal);

    public IReadOnlySet<AssetKey> AssetKeys => _assetKeys;
    public IReadOnlySet<string> ImageParameters => _imageParameters;

    public static void ValidateImageSource(string source)
    {
        if (source.Contains("[[", StringComparison.Ordinal))
        {
            throw new AssetReferenceException();
        }
    }

    public void AddAsset(string name)
    {
        if (!AssetKey.TryParse(name, out var key) || key.Value != name)
        {
            throw new AssetReferenceException();
        }

        if (_assetKeys.Count == MaxAssets && !_assetKeys.Contains(key))
        {
            throw new AssetReferenceException();
        }

        _assetKeys.Add(key);
    }

    public void AddImageParameter(string name)
    {
        if (NameValidator.TryParse(name, out var normalized) && name == normalized)
        {
            _imageParameters.Add(name);
        }
    }
}
