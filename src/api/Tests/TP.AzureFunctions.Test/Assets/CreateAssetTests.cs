using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Assets;
using TP.AzureFunctions.Assets;
using TP.Domain.Assets;
using Xunit;

namespace TP.AzureFunctions.Test.Assets;

public sealed class CreateAssetTests
{
    private readonly Mock<IAssetDecoder> _decoder = new(MockBehavior.Strict);
    private readonly Mock<IAssetRepository> _repository = new(MockBehavior.Strict);
    private readonly CreateAsset _function;

    public CreateAssetTests()
    {
        _function = new CreateAsset(new CreateAssetHandler(_decoder.Object, _repository.Object));
    }

    [Fact]
    public void RunAsync_Trigger_UsesPostAssetsRouteAndWorkerAuth() =>
        HttpTriggerAssert.Matches<CreateAsset>(nameof(CreateAsset.RunAsync), "post", "assets");

    [Fact]
    public async Task RunAsync_MultipartUpload_CreatesAssetForCaller()
    {
        var token = TestContext.Current.CancellationToken;
        var owner = Guid.NewGuid();
        var request = HttpTestRequest.SignedIn(userId: owner).Request;
        using var body = Upload();
        await SetBodyAsync(request, body);
        var image = new DecodedAsset(100, 80, "image/jpeg", new byte[] { 3, 4 });
        _decoder.Setup(decoder => decoder.Decode(It.Is<ReadOnlyMemory<byte>>(
            bytes => bytes.ToArray().SequenceEqual(new byte[] { 1, 2 })))).Returns(image);
        _repository.Setup(store => store.CreateAsync(owner, AssetKey.Parse("Logo"), image, token))
            .Returns(Task.CompletedTask);

        var result = Assert.IsType<ObjectResult>(await _function.RunAsync(request, token));

        Assert.Equal(201, result.StatusCode);
        Assert.Equal(new AssetSummaryResponse("Logo", 100, 80), result.Value);
        _repository.VerifyAll();
    }

    [Fact]
    public async Task RunAsync_InvalidKey_RejectsBeforeDecoding()
    {
        var request = HttpTestRequest.SignedIn().Request;
        using var body = Upload(key: "nested/Logo");
        await SetBodyAsync(request, body);

        await Assert.ThrowsAsync<AssetInputException>(() =>
            _function.RunAsync(request, TestContext.Current.CancellationToken));
        _decoder.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("key")]
    [InlineData("ownerId")]
    [InlineData("file")]
    public async Task RunAsync_ExtraPart_RejectsBeforeDecoding(string field)
    {
        var request = HttpTestRequest.SignedIn().Request;
        using var body = Upload();
        body.Add(new StringContent("extra"), field);
        await SetBodyAsync(request, body);

        var error = await Assert.ThrowsAsync<AssetInputException>(() =>
            _function.RunAsync(request, TestContext.Current.CancellationToken));

        Assert.Equal(AssetInputError.Invalid, error.Error);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(32768)]
    public async Task RunAsync_OversizedWithoutContentLength_RejectsBeforeDecoding(int excess)
    {
        var request = HttpTestRequest.SignedIn().Request;
        using var body = Upload(new byte[5 * 1024 * 1024 + excess]);
        await SetBodyAsync(request, body);

        var error = await Assert.ThrowsAsync<AssetInputException>(() =>
            _function.RunAsync(request, TestContext.Current.CancellationToken));

        Assert.Equal(AssetInputError.TooLarge, error.Error);
    }

    private static MultipartFormDataContent Upload(byte[]? content = null, string key = "  Logo  ") =>
        new()
        {
            { new StringContent(key), "key" },
            { new ByteArrayContent(content ?? [1, 2]), "file", "unrelated.png" }
        };

    private static async Task SetBodyAsync(HttpRequest request, MultipartFormDataContent body)
    {
        request.ContentType = body.Headers.ContentType?.ToString();
        request.Body = await body.ReadAsStreamAsync(TestContext.Current.CancellationToken);
    }
}
