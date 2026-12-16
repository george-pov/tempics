using Azure;
using Azure.Data.Tables;
using Azure.Identity;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.TableStorage.Templates;

public sealed class TemplateParameterRepository(TableClient tableClient) : IParameterRepository
{
    internal const string TableName = "TemplateParameters";

    public async Task<IReadOnlyList<TemplateParameter>> ListAsync(
        Guid userId, Guid templateId, CancellationToken cancellationToken)
    {
        var rows = await ReadRowsAsync(GetPartition(userId, templateId), cancellationToken);
        return rows
            .Select(row => TemplateParameter.Restore(
                Guid.Parse(row.RowKey), row.Name, Enum.Parse<ParameterType>(row.ParameterType)))
            .ToArray();
    }

    public async Task CreateAsync(
        Guid userId, Guid templateId, TemplateParameter parameter, CancellationToken cancellationToken)
    {
        var partition = GetPartition(userId, templateId);
        var rows = await ReadRowsAsync(partition, cancellationToken);
        if (rows.Any(row => row.Name == parameter.Name))
        {
            throw new ParameterExistsException();
        }

        try
        {
            await tableClient.AddEntityAsync(TemplateParameterEntity.FromParameter(partition, parameter), cancellationToken);
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    public async Task<bool> RenameAsync(
        Guid userId, Guid templateId, Guid parameterId, string newName, CancellationToken cancellationToken)
    {
        var rows = await ReadRowsAsync(GetPartition(userId, templateId), cancellationToken);
        var rowKey = parameterId.ToString("D");
        var row = rows.Find(item => item.RowKey == rowKey);
        if (row is null)
        {
            return false;
        }

        if (rows.Any(item => item.RowKey != rowKey && item.Name == newName))
        {
            throw new ParameterExistsException();
        }

        row.Name = newName;
        try
        {
            await tableClient.UpdateEntityAsync(row, ETag.All, TableUpdateMode.Merge, cancellationToken);
            return true;
        }
        catch (RequestFailedException exception) when (IsMissingEntity(exception))
        {
            return false;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    public async Task<bool> DeleteAsync(
        Guid userId, Guid templateId, Guid parameterId, CancellationToken cancellationToken)
    {
        var partition = GetPartition(userId, templateId);
        var rows = await ReadRowsAsync(partition, cancellationToken);
        var rowKey = parameterId.ToString("D");
        var row = rows.Find(item => item.RowKey == rowKey);
        if (row is null)
        {
            return false;
        }

        try
        {
            await tableClient.DeleteEntityAsync(partition, row.RowKey, cancellationToken: cancellationToken);
            return true;
        }
        catch (RequestFailedException exception) when (IsMissingEntity(exception))
        {
            return true;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    private async Task<List<TemplateParameterEntity>> ReadRowsAsync(
        string partition, CancellationToken cancellationToken)
    {
        string[] select =
        [
            nameof(TemplateParameterEntity.PartitionKey),
            nameof(TemplateParameterEntity.RowKey),
            nameof(TemplateParameterEntity.Name),
            nameof(TemplateParameterEntity.ParameterType)
        ];
        var rows = new List<TemplateParameterEntity>();
        try
        {
            var query = tableClient.QueryPartition<TemplateParameterEntity>(partition, select, cancellationToken);
            await foreach (var row in query.WithCancellation(cancellationToken))
            {
                rows.Add(row);
            }
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }

        return rows;
    }

    private static bool IsMissingEntity(RequestFailedException exception) =>
        exception.Status == 404 && exception.ErrorCode is "EntityNotFound" or "ResourceNotFound";

    private static bool IsStorageFailure(Exception exception) =>
        exception is RequestFailedException or AuthenticationFailedException or HttpRequestException;

    private static string GetPartition(Guid userId, Guid templateId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(templateId, Guid.Empty);
        return $"{userId:D}-{templateId:D}";
    }
}
