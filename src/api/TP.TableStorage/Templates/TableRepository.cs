using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using Azure.Identity;
using TP.Application.Templates;
using TP.Domain.Templates;

namespace TP.TableStorage.Templates;

public sealed class TableRepository(TableClient tableClient) : ITemplateRepository
{
    internal const string TableName = "Templates";

    private readonly TableClient _tableClient = tableClient;

    public async Task CreateAsync(Template template, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(template);

        try
        {
            await _tableClient.AddEntityAsync(TemplateEntity.FromTemplate(template), cancellationToken);
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    public async Task<IReadOnlyList<TemplateSummary>> ListAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID must be a nonempty GUID.", nameof(userId));
        }

        var partition = userId.ToString("D");
        string[] select = [nameof(TemplateEntity.RowKey), nameof(TemplateEntity.UserId), nameof(TemplateEntity.Name)];
        try
        {
            var query = _tableClient.QueryPartition<TemplateEntity>(partition, select, cancellationToken, maxPerPage: 1000);

            var items = new List<TemplateSummary>();
            await foreach (var entity in query.WithCancellation(cancellationToken))
            {
                var id = ReadId(entity, partition);
                items.Add(new TemplateSummary(id, entity.Name));
            }

            return items;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    public async Task<Template?> FindAsync(
        Guid userId, Guid id, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty || id == Guid.Empty)
        {
            throw new ArgumentException("Template keys must be nonempty GUIDs.");
        }

        var partition = userId.ToString("D");
        var row = id.ToString("D");
        try
        {
            var response = await _tableClient.GetEntityAsync<TemplateEntity>(
                partition, row, cancellationToken: cancellationToken);
            return MapTemplate(response.Value, userId, id);
        }
        catch (RequestFailedException exception) when (IsMissingEntity(exception))
        {
            return null;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    public async Task UpdateAsync(Template template, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentException.ThrowIfNullOrWhiteSpace(template.Version);
        ArgumentOutOfRangeException.ThrowIfEqual(template.Version, "*");

        try
        {
            await _tableClient.UpdateEntityAsync(
                TemplateEntity.FromTemplate(template), new ETag(template.Version), TableUpdateMode.Replace,
                cancellationToken);
        }
        catch (RequestFailedException exception) when (IsMissingEntity(exception))
        {
            throw new TemplateNotFoundException();
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty || id == Guid.Empty)
        {
            throw new ArgumentException("Template keys must be nonempty GUIDs.");
        }

        var partition = userId.ToString("D");
        var row = id.ToString("D");
        if (await ReadOwnedEntityAsync(partition, row, cancellationToken) is null)
        {
            return false;
        }

        try
        {
            await _tableClient.DeleteEntityAsync(
                partition, row, cancellationToken: cancellationToken);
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

    private async Task<TemplateEntity?> ReadOwnedEntityAsync(
        string partition, string row, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _tableClient.GetEntityAsync<TemplateEntity>(
                partition, row,
                select: [nameof(TemplateEntity.PartitionKey), nameof(TemplateEntity.RowKey),
                    nameof(TemplateEntity.UserId)],
                cancellationToken: cancellationToken);
            var entity = response.Value;
            ValidateOwnedEntity(entity, partition, row);

            return entity;
        }
        catch (RequestFailedException exception) when (IsMissingEntity(exception))
        {
            return null;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new TemplateUnavailableException();
        }
    }

    private static void ValidateOwnedEntity(TemplateEntity entity, string partition, string row)
    {
        if (entity.PartitionKey != partition || entity.RowKey != row ||
            entity.UserId != partition)
        {
            throw new TemplateUnavailableException();
        }
    }

    private static bool IsMissingEntity(RequestFailedException exception) =>
        exception.Status == 404 &&
        (exception.ErrorCode is "EntityNotFound" or "ResourceNotFound");

    private static bool IsStorageFailure(Exception exception) =>
        exception is RequestFailedException or AuthenticationFailedException or HttpRequestException;

    private static Template MapTemplate(TemplateEntity entity, Guid userId, Guid id)
    {
        ValidateOwnedEntity(entity, userId.ToString("D"), id.ToString("D"));
        if (string.IsNullOrWhiteSpace(entity.Name) ||
            string.IsNullOrEmpty(entity.Template))
        {
            throw new TemplateUnavailableException();
        }

        try
        {
            var parameters = ParameterJson.Deserialize(entity.ParametersJson);
            return Template.Restore(userId, id, entity.Name, entity.Template, parameters, entity.ETag.ToString());
        }
        catch (Exception exception) when (exception is JsonException or ParameterInputException)
        {
            throw new TemplateUnavailableException();
        }
    }

    private static Guid ReadId(TemplateEntity entity, string partition)
    {
        if (entity.UserId != partition ||
            !Guid.TryParseExact(entity.RowKey, "D", out var id) ||
            id == Guid.Empty || entity.RowKey != id.ToString("D") ||
            string.IsNullOrWhiteSpace(entity.Name))
        {
            throw new TemplateUnavailableException();
        }

        return id;
    }
}
