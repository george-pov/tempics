using Moq;
using TP.Application.Images;
using Xunit;

namespace TP.Application.Test.Images;

public sealed class ListImagesHandlerTests
{
    [Fact]
    public async Task HandleAsync_Owner_ReturnsImagesInRepositoryOrder()
    {
        var owner = Guid.NewGuid();
        var token = TestContext.Current.CancellationToken;
        var created = DateTimeOffset.UnixEpoch;
        ImageSummary[] images =
        [
            new(Guid.NewGuid(), "z.png", created.AddDays(1), "Z"),
            new(Guid.NewGuid(), "a.png", created, "A")
        ];
        var repository = new Mock<IImageRepository>(MockBehavior.Strict);
        repository.Setup(store => store.ListAsync(owner, token)).ReturnsAsync(images);

        var result = await new ListImagesHandler(repository.Object).HandleAsync(owner, token);

        Assert.Equal(images, result);
    }
}
