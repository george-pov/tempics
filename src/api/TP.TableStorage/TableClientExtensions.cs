using Azure;
using Azure.Data.Tables;

namespace TP.TableStorage;

internal static class TableClientExtensions
{
    internal static AsyncPageable<TEntity> QueryPartition<TEntity>(
        this TableClient tableClient,
        string partitionKey,
        IEnumerable<string> select,
        CancellationToken cancellationToken,
        int? maxPerPage = null)
        where TEntity : class, ITableEntity =>
        tableClient.QueryAsync<TEntity>(
            entity => entity.PartitionKey == partitionKey,
            maxPerPage: maxPerPage,
            select: select,
            cancellationToken: cancellationToken);
}
