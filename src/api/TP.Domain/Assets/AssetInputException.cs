namespace TP.Domain.Assets;

public sealed class AssetInputException(AssetInputError error = AssetInputError.Invalid)
    : Exception("Invalid asset input.")
{
    public AssetInputError Error { get; } = error;
}
