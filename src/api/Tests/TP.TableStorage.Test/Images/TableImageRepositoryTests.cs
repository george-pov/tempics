using System.Linq.Expressions;
using Azure;
using Azure.Data.Tables;
using Moq;
using TP.Application.Images;
using TP.TableStorage.Images;
using Xunit;

namespace TP.TableStorage.Test.Images;

public sealed class TableImageRepositoryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FindFileAsync_QueriesOwnerAndImageKeys_ReturnsOnlyMatchingFile(bool exists)
    {
        var owner = Guid.NewGuid();
        var image = new ImageSummary(Guid.NewGuid(), "image.png", DateTimeOffset.UtcNow, "Template");
        var row = Row(owner, image);
        var client = new Mock<TableClient>(MockBehavior.Strict);
        var token = TestContext.Current.CancellationToken;
        var request = client.Setup(table => table.GetEntityAsync<ImageEntity>(
            owner.ToString("D"), image.Id.ToString("D"), It.IsAny<IEnumerable<string>>(), token));
        if (exists)
        {
            request.ReturnsAsync(Response.FromValue(row, Mock.Of<Response>()));
        }
        else
        {
            request.ThrowsAsync(new RequestFailedException(404, "Missing row"));
        }

        var result = await new TableImageRepository(client.Object).FindFileAsync(owner, image.Id, token);

        Assert.Equal(exists ? new ImageFile(row.Filename, row.BlobName) : null, result);
        client.VerifyAll();
    }

    [Fact]
    public async Task ListAsync_QueriesOwnerPartition_ReturnsOrderedSummaries()
    {
        var owner = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
        var first = new ImageSummary(ImageId(1), "first.png", now, "first");
        var second = new ImageSummary(ImageId(2), "second.png", now, "second");
        var older = new ImageSummary(Guid.NewGuid(), "older.png", now.AddDays(-1), "older");
        var client = new Mock<TableClient>(MockBehavior.Strict);
        client.Setup(table => table.QueryAsync(
                It.IsAny<Expression<Func<ImageEntity, bool>>>(), null,
                It.IsAny<IEnumerable<string>>(), CancellationToken.None))
            .Returns(AsyncPageable<ImageEntity>.FromPages(
                [Page<ImageEntity>.FromValues(
                    [Row(owner, older), Row(owner, second), Row(owner, first)], null, Mock.Of<Response>())]));
        var repository = new TableImageRepository(client.Object);

        var items = await repository.ListAsync(owner, CancellationToken.None);

        Assert.Equal([first, second, older], items);
        client.Verify(table => table.QueryAsync(
            It.Is<Expression<Func<ImageEntity, bool>>>(filter => SelectsOwnerPartition(filter, owner, first)),
            null,
            It.Is<IEnumerable<string>>(columns => !columns.Contains(nameof(ImageEntity.BlobName))),
            CancellationToken.None), Times.Once);
    }

    private static bool SelectsOwnerPartition(
        Expression<Func<ImageEntity, bool>> filter, Guid owner, ImageSummary image)
    {
        var matches = filter.Compile();
        return matches(Row(owner, image)) && !matches(Row(Guid.Empty, image));
    }

    private static Guid ImageId(int number) => Guid.Parse($"00000000-0000-0000-0000-{number:x12}");

    private static ImageEntity Row(Guid owner, ImageSummary summary) =>
        new()
        {
            PartitionKey = owner.ToString("D"),
            RowKey = summary.Id.ToString("D"),
            Filename = summary.Filename,
            CreatedUtc = summary.CreatedUtc,
            TemplateName = summary.TemplateName,
            BlobName = "private"
        };
}
