using System.Linq.Expressions;
using Azure;
using Azure.Data.Tables;
using TP.Application.Images;
using TP.TableStorage.Images;
using Xunit;

namespace TP.Api.Tests.Images;

public sealed class TableImageRepositoryTests
{
    [Fact]
    public async Task ListAsync_MixedOwners_ReturnsOwnedImagesInOrder()
    {
        var owner = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
        var first = new ImageSummary(ImageId(1), "first.png", now, "first");
        var second = new ImageSummary(ImageId(2), "second.png", now, "second");
        var older = new ImageSummary(Guid.NewGuid(), "older.png", now.AddDays(-1), "older");
        var foreign = new ImageSummary(Guid.NewGuid(), "foreign.png", now.AddDays(1), "foreign");
        var client = new ImageTable(
            Row(owner, older),
            Row(owner, second),
            Row(Guid.NewGuid(), foreign),
            Row(owner, first));
        var repository = new TableImageRepository(client);

        var items = await repository.ListAsync(owner, CancellationToken.None);

        Assert.Equal([first, second, older], items);
        Assert.Equal($"PartitionKey eq '{owner:D}'", client.Filter);
        var selected = client.Selected;
        Assert.NotNull(selected);
        Assert.DoesNotContain(nameof(ImageEntity.BlobName), selected);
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

    private sealed class ImageTable(params ImageEntity[] rows) : TableClient
    {
        public string? Filter { get; private set; }
        public IReadOnlyList<string>? Selected { get; private set; }

        public override AsyncPageable<T> QueryAsync<T>(
            Expression<Func<T, bool>> filter,
            int? maxPerPage = null,
            IEnumerable<string>? select = null,
            CancellationToken cancellationToken = default)
        {
            Filter = CreateQueryFilter(filter);
            Selected = select?.ToArray();
            var matches = rows.Cast<T>().Where(filter.Compile()).ToArray();
            return AsyncPageable<T>.FromPages(
                [Page<T>.FromValues(matches, null, null!)]);
        }
    }
}
