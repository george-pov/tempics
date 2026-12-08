using System.Linq.Expressions;
using Azure;
using Azure.Data.Tables;
using Azure.Identity;
using Moq;
using TP.Application.Templates;
using TP.Domain.Templates;
using TP.TableStorage.Templates;
using Xunit;

namespace TP.TableStorage.Test.Templates;

public sealed class TableTemplateRepositoryTests
{
    private static readonly Guid UserId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Id = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly string Partition = UserId.ToString("D");
    private static readonly string RowKey = Id.ToString("D");
    private static readonly Template StoredTemplate = Template.Restore(UserId, Id, "Invoice", "  <Border />  ");
    private readonly Mock<TableClient> _table;
    private readonly TableTemplateRepository _repository;

    public TableTemplateRepositoryTests()
    {
        _table = new Mock<TableClient>(MockBehavior.Strict);
        _repository = new TableTemplateRepository(_table.Object);
    }

    [Fact]
    public async Task CreateAsync_ValidTemplate_InsertsOwnedEntity()
    {
        using var cancellation = new CancellationTokenSource();
        _table.Setup(client => client.AddEntityAsync(It.IsAny<TemplateEntity>(), cancellation.Token))
            .ReturnsAsync(Mock.Of<Response>());

        await _repository.CreateAsync(StoredTemplate, cancellation.Token);

        _table.Verify(client => client.AddEntityAsync(
            It.Is<TemplateEntity>(entity => entity.PartitionKey == Partition &&
                entity.RowKey == RowKey && entity.UserId == Partition &&
                entity.Name == StoredTemplate.Name && entity.Template == StoredTemplate.Axaml),
            cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ProviderFailure_ThrowsSafeUnavailableError()
    {
        _table.Setup(client => client.AddEntityAsync(It.IsAny<TemplateEntity>(), CancellationToken.None))
            .ThrowsAsync(ProviderError(503));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.CreateAsync(StoredTemplate, CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_MultiplePages_ReturnsAllOwnerMetadata()
    {
        var second = Row();
        second.RowKey = Guid.NewGuid().ToString("D");
        second.Name = "Second";
        var response = Mock.Of<Response>();
        var pages = new[]
        {
            Page<TemplateEntity>.FromValues([Row()], "next", response),
            Page<TemplateEntity>.FromValues([second], null, response)
        };
        using var cancellation = new CancellationTokenSource();
        _table.Setup(client => client.QueryAsync(
                It.IsAny<Expression<Func<TemplateEntity, bool>>>(), 1000,
                It.IsAny<IEnumerable<string>>(), cancellation.Token))
            .Returns(AsyncPageable<TemplateEntity>.FromPages(pages));

        var result = await _repository.ListAsync(UserId, cancellation.Token);

        Assert.Equal([new TemplateSummary(Id, StoredTemplate.Name),
            new TemplateSummary(Guid.Parse(second.RowKey), second.Name)], result);
        _table.Verify(client => client.QueryAsync(
            It.Is<Expression<Func<TemplateEntity, bool>>>(filter =>
                SelectsOwnerPartition(filter)), 1000,
            It.Is<IEnumerable<string>>(columns => columns.SequenceEqual(
                new[] { nameof(TemplateEntity.RowKey), nameof(TemplateEntity.UserId), nameof(TemplateEntity.Name) })),
            cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task ListAsync_CorruptOwner_FailsClosed()
    {
        var row = Row();
        row.UserId = Guid.NewGuid().ToString("D");
        _table.Setup(client => client.QueryAsync(
                It.IsAny<Expression<Func<TemplateEntity, bool>>>(), 1000,
                It.IsAny<IEnumerable<string>>(), CancellationToken.None))
            .Returns(AsyncPageable<TemplateEntity>.FromPages(
                [Page<TemplateEntity>.FromValues([row], null, Mock.Of<Response>())]));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.ListAsync(UserId, CancellationToken.None));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ListAsync_ProviderFailure_ThrowsSafeUnavailableError(bool afterFirstPage)
    {
        var query = _table.Setup(client => client.QueryAsync(
            It.IsAny<Expression<Func<TemplateEntity, bool>>>(), 1000,
            It.IsAny<IEnumerable<string>>(), CancellationToken.None));
        if (afterFirstPage)
        {
            query.Returns(AsyncPageable<TemplateEntity>.FromPages(FailingPages()));
        }
        else
        {
            query.Throws(ProviderError(503));
        }

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.ListAsync(UserId, CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_RequestCanceled_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _table.Setup(client => client.QueryAsync(
                It.IsAny<Expression<Func<TemplateEntity, bool>>>(), 1000,
                It.IsAny<IEnumerable<string>>(), cancellation.Token))
            .Throws(new OperationCanceledException(cancellation.Token));

        var failure = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _repository.ListAsync(UserId, cancellation.Token));
        Assert.Equal(cancellation.Token, failure.CancellationToken);
    }

    [Theory]
    [InlineData("Invoice")]
    [InlineData("  Old invoice.png  ")]
    public async Task FindAsync_Owner_ReturnsExactStoredFields(string name)
    {
        using var cancellation = new CancellationTokenSource();
        var row = Row();
        row.Name = name;
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(Partition, RowKey, null, cancellation.Token))
            .ReturnsAsync(Response.FromValue(row, Mock.Of<Response>()));

        var result = await _repository.FindAsync(UserId, Id, cancellation.Token);

        Assert.NotNull(result);
        Assert.Equal(UserId, result.UserId);
        Assert.Equal(Id, result.Id);
        Assert.Equal(name, result.Name);
        Assert.Equal(StoredTemplate.Axaml, result.Axaml);
    }

    [Theory]
    [InlineData("partition")]
    [InlineData("row")]
    [InlineData("owner")]
    public async Task FindAsync_CorruptStoredKeys_FailsClosed(string field)
    {
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(Partition, RowKey, null, CancellationToken.None))
            .ReturnsAsync(Response.FromValue(CorruptRow(field), Mock.Of<Response>()));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.FindAsync(UserId, Id, CancellationToken.None));
    }

    [Theory]
    [InlineData("EntityNotFound")]
    [InlineData("ResourceNotFound")]
    public async Task FindAsync_MissingEntity_ReturnsNull(string code)
    {
        var otherUser = Guid.NewGuid();
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(
                otherUser.ToString("D"), RowKey, null, CancellationToken.None))
            .ThrowsAsync(ProviderError(404, code));

        Assert.Null(await _repository.FindAsync(otherUser, Id, CancellationToken.None));
    }

    [Theory]
    [InlineData("TableNotFound")]
    [InlineData("ServiceUnavailable")]
    [InlineData("CredentialFailure")]
    public async Task FindAsync_ProviderFailure_ThrowsSafeUnavailableError(string code)
    {
        Exception exception = code switch
        {
            "TableNotFound" => ProviderError(404, code),
            "CredentialFailure" => new AuthenticationFailedException("Private provider details"),
            _ => ProviderError(503, code)
        };
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(Partition, RowKey, null, CancellationToken.None))
            .ThrowsAsync(exception);

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.FindAsync(UserId, Id, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_ExistingOwner_ReplacesOnlyOwnedRow()
    {
        using var cancellation = new CancellationTokenSource();
        GivenOwnedRow(cancellation.Token);
        var updated = Template.Restore(UserId, Id, "Edited", "  New text  ");
        _table.Setup(client => client.UpdateEntityAsync(
                It.IsAny<TemplateEntity>(), ETag.All, TableUpdateMode.Replace, cancellation.Token))
            .ReturnsAsync(Mock.Of<Response>());

        Assert.True(await _repository.UpdateAsync(updated, cancellation.Token));

        _table.Verify(client => client.UpdateEntityAsync(
            It.Is<TemplateEntity>(entity => entity.PartitionKey == Partition &&
                entity.RowKey == RowKey && entity.UserId == Partition &&
                entity.Name == updated.Name && entity.Template == updated.Axaml),
            ETag.All, TableUpdateMode.Replace, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ExistingOwner_DeletesOnlyOwnedRow()
    {
        using var cancellation = new CancellationTokenSource();
        GivenOwnedRow(cancellation.Token);
        _table.Setup(client => client.DeleteEntityAsync(Partition, RowKey, default, cancellation.Token))
            .ReturnsAsync(Mock.Of<Response>());

        Assert.True(await _repository.DeleteAsync(UserId, Id, cancellation.Token));

        _table.Verify(client => client.DeleteEntityAsync(Partition, RowKey, default, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(true, "EntityNotFound")]
    [InlineData(true, "ResourceNotFound")]
    [InlineData(false, "EntityNotFound")]
    [InlineData(false, "ResourceNotFound")]
    public async Task MutationAsync_MissingOwnerRead_DoesNotWrite(bool update, string code)
    {
        var token = TestContext.Current.CancellationToken;
        OwnerRead(token).ThrowsAsync(ProviderError(404, code));

        Assert.False(await MutateAsync(update, token));
    }

    [Theory]
    [InlineData(true, "partition")]
    [InlineData(true, "row")]
    [InlineData(true, "owner")]
    [InlineData(false, "partition")]
    [InlineData(false, "row")]
    [InlineData(false, "owner")]
    public async Task MutationAsync_CorruptOwnerRead_FailsBeforeWrite(bool update, string field)
    {
        var token = TestContext.Current.CancellationToken;
        OwnerRead(token).ReturnsAsync(Response.FromValue(CorruptRow(field), Mock.Of<Response>()));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() => MutateAsync(update, token));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MutationAsync_MissingTableOnOwnerRead_FailsBeforeWrite(bool update)
    {
        var token = TestContext.Current.CancellationToken;
        OwnerRead(token).ThrowsAsync(ProviderError(404, "TableNotFound"));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() => MutateAsync(update, token));
    }

    [Theory]
    [InlineData("EntityNotFound")]
    [InlineData("ResourceNotFound")]
    public async Task UpdateAsync_RowRemovedAfterRead_ReturnsFalse(string code)
    {
        var token = TestContext.Current.CancellationToken;
        GivenOwnedRow(token);
        _table.Setup(client => client.UpdateEntityAsync(
                It.IsAny<TemplateEntity>(), ETag.All, TableUpdateMode.Replace, token))
            .ThrowsAsync(ProviderError(404, code));

        Assert.False(await _repository.UpdateAsync(StoredTemplate, token));
    }

    [Theory]
    [InlineData("EntityNotFound")]
    [InlineData("ResourceNotFound")]
    public async Task DeleteAsync_RowRemovedAfterRead_ReturnsTrue(string code)
    {
        var token = TestContext.Current.CancellationToken;
        GivenOwnedRow(token);
        _table.Setup(client => client.DeleteEntityAsync(Partition, RowKey, default, token))
            .ThrowsAsync(ProviderError(404, code));

        Assert.True(await _repository.DeleteAsync(UserId, Id, token));
    }

    [Theory]
    [InlineData(true, 404, "TableNotFound")]
    [InlineData(true, 412, "UpdateConditionNotSatisfied")]
    [InlineData(false, 404, "TableNotFound")]
    public async Task MutationAsync_WriteFailure_ThrowsSafeUnavailableError(bool update, int status, string code)
    {
        var token = TestContext.Current.CancellationToken;
        GivenOwnedRow(token);
        Write(update, token).ThrowsAsync(ProviderError(status, code));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() => MutateAsync(update, token));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MutationAsync_WriteCanceled_PropagatesCancellation(bool update)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        GivenOwnedRow(cancellation.Token);
        Write(update, cancellation.Token).ThrowsAsync(new OperationCanceledException(cancellation.Token));

        var failure = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            MutateAsync(update, cancellation.Token));
        Assert.Equal(cancellation.Token, failure.CancellationToken);
    }

    private void GivenOwnedRow(CancellationToken token) =>
        OwnerRead(token).ReturnsAsync(Response.FromValue(Row(), Mock.Of<Response>()));

    private Moq.Language.Flow.ISetup<TableClient, Task<Response<TemplateEntity>>> OwnerRead(CancellationToken token) =>
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(Partition, RowKey,
            It.Is<IEnumerable<string>>(columns => columns.SequenceEqual(new[]
            {
                nameof(TemplateEntity.PartitionKey), nameof(TemplateEntity.RowKey), nameof(TemplateEntity.UserId)
            })), token));

    private Moq.Language.Flow.ISetup<TableClient, Task<Response>> Write(bool update, CancellationToken token) =>
        update
            ? _table.Setup(client => client.UpdateEntityAsync(
                It.IsAny<TemplateEntity>(), ETag.All, TableUpdateMode.Replace, token))
            : _table.Setup(client => client.DeleteEntityAsync(Partition, RowKey, default, token));

    private Task<bool> MutateAsync(bool update, CancellationToken token) =>
        update ? _repository.UpdateAsync(StoredTemplate, token) : _repository.DeleteAsync(UserId, Id, token);

    private static bool SelectsOwnerPartition(Expression<Func<TemplateEntity, bool>> filter)
    {
        var matches = filter.Compile();
        return matches(Row()) && !matches(new TemplateEntity { PartitionKey = "other", UserId = Partition });
    }

    private static IEnumerable<Page<TemplateEntity>> FailingPages()
    {
        yield return Page<TemplateEntity>.FromValues([Row()], "next", Mock.Of<Response>());
        throw ProviderError(503);
    }

    private static RequestFailedException ProviderError(int status, string code = "Unavailable") =>
        new(status, "Private provider details", code, null);

    private static TemplateEntity Row() => TemplateEntity.FromTemplate(StoredTemplate);

    private static TemplateEntity CorruptRow(string field)
    {
        var row = Row();
        var wrong = Guid.NewGuid().ToString("D");
        switch (field)
        {
            case "partition": row.PartitionKey = wrong; break;
            case "row": row.RowKey = wrong; break;
            default: row.UserId = wrong; break;
        }

        return row;
    }
}
