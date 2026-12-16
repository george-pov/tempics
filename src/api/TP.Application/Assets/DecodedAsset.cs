namespace TP.Application.Assets;

public sealed record DecodedAsset(int Width, int Height, string ContentType, ReadOnlyMemory<byte> ImageBytes);
