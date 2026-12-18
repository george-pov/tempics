using TP.Domain.Assets;
using Xunit;

namespace TP.Domain.Test.Assets;

public sealed class ImageUploadPolicyTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(5 * 1024 * 1024)]
    public void ValidateSize_ValidLength_AcceptsImage(long size) =>
        ImageUploadPolicy.ValidateSize(size);

    [Theory]
    [InlineData(0, AssetInputError.Invalid)]
    [InlineData(5 * 1024 * 1024 + 1, AssetInputError.TooLarge)]
    public void ValidateSize_InvalidLength_RejectsImage(long size, AssetInputError expected)
    {
        var error = Assert.Throws<AssetInputException>(() => ImageUploadPolicy.ValidateSize(size));

        Assert.Equal(expected, error.Error);
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(2048, 2048, true)]
    [InlineData(0, 1, false)]
    [InlineData(1, -1, false)]
    [InlineData(2049, 1, false)]
    [InlineData(1, 2049, false)]
    public void HasValidDimensions_ImageSize_ChecksBothSides(int width, int height, bool expected) =>
        Assert.Equal(expected, ImageUploadPolicy.HasValidDimensions(width, height));

    [Theory]
    [InlineData("image/png", true)]
    [InlineData("image/jpeg", true)]
    [InlineData("image/webp", true)]
    [InlineData("image/bmp", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("image/svg+xml", false)]
    [InlineData("text/html", false)]
    public void Supports_ContentType_RecognizesAllowedFormats(string? type, bool expected) =>
        Assert.Equal(expected, ImageUploadPolicy.Supports(type));
}
