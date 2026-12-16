namespace TP.Application.Assets;

public enum AssetInputError
{
    Invalid,
    TooLarge,
    Unsupported
}

public sealed class AssetInputException(AssetInputError error = AssetInputError.Invalid)
    : Exception("Invalid asset input.")
{
    public AssetInputError Error { get; } = error;
}
