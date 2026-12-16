namespace TP.Application.Assets;

public interface IAssetDecoder
{
    DecodedAsset Decode(ReadOnlyMemory<byte> imageBytes);
}
