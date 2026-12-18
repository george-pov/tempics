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

    // This row sorts before the parameter GUIDs, even when a partition spans pages.
    private const string VersionKey = "!version";
    private static readonly string[] Columns =
    [
        nameof(TemplateParameterEntity.PartitionKey),
        nameof(TemplateParameterEntity.RowKey),
        nameof(TemplateParameterEntity.Timestamp),
        nameof(TemplateParameterEntity.Name),
        nameof(TemplateParameterEntity.ParameterType)
    ];

    public async Task<ParameterSnapshot> GetAsync(Guid userId, Guid templateId, CancellationToken cancellationToken)
    {
        var partition = GetPartition(userId, templateId);
        var parameters = new List<TemplateParameter>();
        string? version = null;
        try
        {
            var query = tableClient.QueryPartition<TemplateParameterEntity>(partition, Columns, cancellationToken);
            await foreach (var row in query.WithCancellation(cancellationToken))
            {
                if (row.RowKey == VersionKey)
                {
                    version = row.ETag.ToString();
                    continue;
                }

                parameters.Add(row.ToParameter());
            }
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }

        return new ParameterSnapshot(new TemplateParameters(parameters), version);
    }

    public Task CreateAsync(
        Guid userId, Guid templateId, TemplateParameter parameter, string? version, CancellationToken cancellationToken)
    {
        var row = TemplateParameterEntity.FromParameter(GetPartition(userId, templateId), parameter);
        return WriteAsync(new TableTransactionAction(TableTransactionActionType.Add, row), version, cancellationToken);
    }

    public Task<bool> RenameAsync(
        Guid userId, Guid templateId, TemplateParameter parameter, string? version, CancellationToken cancellationToken)
    {
        var row = TemplateParameterEntity.FromParameter(GetPartition(userId, templateId), parameter);
        var change = new TableTransactionAction(TableTransactionActionType.UpdateMerge, row, ETag.All);
        return WriteAsync(change, version, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        Guid userId, Guid templateId, Guid parameterId, CancellationToken cancellationToken)
    {
        var snapshot = await GetAsync(userId, templateId, cancellationToken);
        if (!snapshot.Parameters.Items.Any(item => item.Id == parameterId))
        {
            return false;
        }

        var row = new TableEntity(GetPartition(userId, templateId), parameterId.ToString("D"));
        var change = new TableTransactionAction(TableTransactionActionType.Delete, row, ETag.All);
        return await WriteAsync(change, snapshot.Version, cancellationToken);
    }

    private async Task<bool> WriteAsync(
        TableTransactionAction change, string? version, CancellationToken cancellationToken)
    {
        // Commit only if the set used to validate names and the image limit is still current.
        var marker = new TableEntity(change.Entity.PartitionKey, VersionKey);
        var guard = version is null
            ? new TableTransactionAction(TableTransactionActionType.Add, marker)
            : new TableTransactionAction(TableTransactionActionType.UpdateReplace, marker, new ETag(version));

        try
        {
            await tableClient.SubmitTransactionAsync([guard, change], cancellationToken);
            return true;
        }
        catch (RequestFailedException exception) when (
            change.ActionType != TableTransactionActionType.Add && IsMissingEntity(exception))
        {
            return change.ActionType == TableTransactionActionType.Delete;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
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
