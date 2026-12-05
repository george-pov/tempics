using Azure.Data.Tables;
using TP.Application.Images;

namespace TP.TableStorage.Images;

public sealed class TableImageRepository(TableClient tableClient) : IImageRepository
{
    internal const string TableName = "Images";

    private static readonly string[] SummaryColumns =
    [
        nameof(ImageEntity.RowKey),
        nameof(ImageEntity.Filename),
        nameof(ImageEntity.CreatedUtc),
        nameof(ImageEntity.TemplateName)
    ];

    public async Task<IReadOnlyList<ImageSummary>> ListAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);

        var rows = GetRows(userId, cancellationToken);

        var items = new List<ImageSummary>();
        await foreach (var row in rows)
        {
            items.Add(new ImageSummary(
                Guid.ParseExact(row.RowKey, "D"),
                row.Filename,
                row.CreatedUtc,
                row.TemplateName));
        }

        return items
            .OrderByDescending(item => item.CreatedUtc)
            .ThenBy(item => item.Id)
            .ToList();
    }

    private IAsyncEnumerable<ImageEntity> GetRows(Guid userId, CancellationToken cancellationToken) =>
        tableClient.QueryAsync<ImageEntity>(
            row => row.PartitionKey == userId.ToString("D"),
            select: SummaryColumns,
            cancellationToken: cancellationToken);
}
