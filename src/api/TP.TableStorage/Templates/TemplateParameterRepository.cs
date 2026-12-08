using Azure;
using Azure.Data.Tables;

namespace TP.TableStorage.Templates;

public sealed class TemplateParameterRepository(TableClient tableClient)
{
    internal const string TableName = "TemplateParameters";

    public async Task CreateAsync(
        Guid userId, Guid templateId, Guid setId, IReadOnlyList<string> names,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(names);
        var partition = GetPartition(userId, templateId);
        var prefix = GetSetPrefix(setId);
        if (names.Count == 0)
        {
            return;
        }

        var actions = new List<TableTransactionAction>(names.Count);
        foreach (var name in names)
        {
            var row = new TemplateParameterEntity
            {
                PartitionKey = partition,
                RowKey = prefix + name,
                Name = name
            };
            actions.Add(new TableTransactionAction(TableTransactionActionType.Add, row));
        }

        await tableClient.SubmitTransactionAsync(actions, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ListAsync(
        Guid userId, Guid templateId, Guid setId, CancellationToken cancellationToken)
    {
        var names = new List<string>();
        await foreach (var row in GetRows(userId, templateId, setId, cancellationToken))
        {
            names.Add(row.Name);
        }

        return names;
    }

    public async Task DeleteAsync(
        Guid userId, Guid templateId, Guid setId, CancellationToken cancellationToken)
    {
        var actions = new List<TableTransactionAction>();
        await foreach (var row in GetRows(userId, templateId, setId, cancellationToken))
        {
            actions.Add(new TableTransactionAction(TableTransactionActionType.Delete, row, ETag.All));
        }

        if (actions.Count > 0)
        {
            await tableClient.SubmitTransactionAsync(actions, cancellationToken);
        }
    }

    private AsyncPageable<TemplateParameterEntity> GetRows(
        Guid userId, Guid templateId, Guid setId, CancellationToken cancellationToken)
    {
        var partition = GetPartition(userId, templateId);
        var prefix = GetSetPrefix(setId);
        // The period sorts directly after the hyphen, bounding all rows in this set.
        var end = $"{setId:D}.";
        var filter = TableClient.CreateQueryFilter(
            $"PartitionKey eq {partition} and RowKey ge {prefix} and RowKey lt {end}");
        return tableClient.QueryAsync<TemplateParameterEntity>(filter, cancellationToken: cancellationToken);
    }

    private static string GetPartition(Guid userId, Guid templateId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(templateId, Guid.Empty);
        return $"{userId:D}-{templateId:D}";
    }

    private static string GetSetPrefix(Guid setId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(setId, Guid.Empty);
        return $"{setId:D}-";
    }
}
