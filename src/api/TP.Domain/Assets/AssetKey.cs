using System.Diagnostics.CodeAnalysis;

namespace TP.Domain.Assets;

public sealed record AssetKey
{
    private AssetKey(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static AssetKey Parse(string? key) =>
        TryParse(key, out var assetKey) ? assetKey : throw new AssetInputException();

    public static bool TryParse(string? key, [NotNullWhen(true)] out AssetKey? assetKey)
    {
        assetKey = NameValidator.TryParse(key, out var normalized) ? new AssetKey(normalized) : null;
        return assetKey is not null;
    }
}
