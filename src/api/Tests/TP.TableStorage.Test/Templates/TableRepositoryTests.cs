using System.Linq.Expressions;
using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using Azure.Identity;
using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;
using TP.TableStorage.Templates;
using Xunit;

namespace TP.TableStorage.Test.Templates;

public sealed class TableRepositoryTests
{
    private static readonly Guid UserId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Id = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly string Partition = UserId.ToString("D");
    private static readonly string RowKey = Id.ToString("D");
    private readonly Template _storedTemplate = Template.Create(UserId, Id, "Invoice", "  <Border />  ");
    private readonly Mock<TableClient> _table;
    private readonly TableRepository _repository;

    public TableRepositoryTests()
    {
        _table = new Mock<TableClient>(MockBehavior.Strict);
        _repository = new TableRepository(_table.Object);
    }

    [Fact]
    public async Task CreateAsync_ValidTemplate_InsertsOwnedEntity()
    {
        using var cancellation = new CancellationTokenSource();
        _table.Setup(client => client.AddEntityAsync(It.IsAny<TemplateEntity>(), cancellation.Token))
            .ReturnsAsync(Mock.Of<Response>());

        await _repository.CreateAsync(_storedTemplate, cancellation.Token);

        _table.Verify(client => client.AddEntityAsync(
            It.Is<TemplateEntity>(entity => entity.PartitionKey == Partition &&
                entity.RowKey == RowKey && entity.UserId == Partition &&
                entity.Name == _storedTemplate.Name && entity.Template == _storedTemplate.Axaml &&
                entity.ParametersJson == "[]"),
            cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ProviderFailure_ThrowsSafeUnavailableError()
    {
        _table.Setup(client => client.AddEntityAsync(It.IsAny<TemplateEntity>(), CancellationToken.None))
            .ThrowsAsync(ProviderError(503));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.CreateAsync(_storedTemplate, CancellationToken.None));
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

        Assert.Equal([new TemplateSummary(Id, _storedTemplate.Name),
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
        Assert.Equal(_storedTemplate.Axaml, result.Axaml);
        Assert.Empty(result.Parameters);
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
    public async Task FindAsync_MixedParameters_RestoresDefinitionsAndVersion()
    {
        var row = Row();
        row.ETag = new ETag("v1");
        row.ParametersJson = """
            [
              {"name":"Guest","parameterType":"text"},
              {"name":"Photo","parameterType":"image"}
            ]
            """;
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(Partition, RowKey, null, CancellationToken.None))
            .ReturnsAsync(Response.FromValue(row, Mock.Of<Response>()));

        var current = await _repository.FindAsync(UserId, Id, CancellationToken.None);

        Assert.NotNull(current);
        Assert.Equal("v1", current.Version);
        Assert.Collection(current.Parameters,
            guest =>
            {
                Assert.Equal("Guest", guest.Name);
                Assert.Equal(ParameterType.Text, guest.ParameterType);
            },
            photo =>
            {
                Assert.Equal("Photo", photo.Name);
                Assert.Equal(ParameterType.Image, photo.ParameterType);
            });
    }

    [Fact]
    public async Task FindAsync_PreviousParameterJson_IgnoresStoredId()
    {
        var row = Row();
        row.ParametersJson = """
            [{"id":"00000000-0000-0000-0000-000000000001","name":"Guest","parameterType":"text"}]
            """;
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(Partition, RowKey, null, CancellationToken.None))
            .ReturnsAsync(Response.FromValue(row, Mock.Of<Response>()));

        var current = await _repository.FindAsync(UserId, Id, CancellationToken.None);

        Assert.NotNull(current);
        Assert.Equal("Guest", Assert.Single(current.Parameters).Name);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("""[{"name":null,"parameterType":"text"}]""")]
    [InlineData("""[{"name":" Guest ","parameterType":"text"}]""")]
    [InlineData("""[{"name":"Guest","parameterType":"text"},{"name":"Guest","parameterType":"image"}]""")]
    [InlineData("""[{"name":"Photo"}]""")]
    [InlineData("""[{"name":"Photo","parameterType":"video"}]""")]
    public async Task FindAsync_InvalidParameterJson_FailsClosed(string json)
    {
        var row = Row();
        row.ParametersJson = json;
        _table.Setup(client => client.GetEntityAsync<TemplateEntity>(Partition, RowKey, null, CancellationToken.None))
            .ReturnsAsync(Response.FromValue(row, Mock.Of<Response>()));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.FindAsync(UserId, Id, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_MixedParameters_ReplacesWholeRowWithReadVersion()
    {
        var token = TestContext.Current.CancellationToken;
        var guest = TemplateParameter.Create("Guest", ParameterType.Text);
        var photo = TemplateParameter.Create("Photo", ParameterType.Image);
        var current = Template.Restore(UserId, Id, "Invoice", "<Border />", [guest, photo], "v1");
        TemplateEntity? saved = null;
        _table.Setup(client => client.UpdateEntityAsync(
                It.IsAny<TemplateEntity>(), new ETag("v1"), TableUpdateMode.Replace, token))
            .Callback<TemplateEntity, ETag, TableUpdateMode, CancellationToken>((change, _, _, _) => saved = change)
            .ReturnsAsync(Mock.Of<Response>());

        await _repository.UpdateAsync(current, token);

        Assert.NotNull(saved);
        Assert.Equal(Partition, saved.PartitionKey);
        Assert.Equal(RowKey, saved.RowKey);
        Assert.Equal(Partition, saved.UserId);
        Assert.Equal("Invoice", saved.Name);
        Assert.Equal("<Border />", saved.Template);
        Assert.NotNull(saved.ParametersJson);
        var entries = JsonSerializer.Deserialize<JsonElement[]>(saved.ParametersJson);
        Assert.NotNull(entries);
        Assert.Equal(2, entries.Length);
        Assert.False(entries[0].TryGetProperty("id", out _));
        Assert.Equal("Guest", entries[0].GetProperty("name").GetString());
        Assert.Equal("text", entries[0].GetProperty("parameterType").GetString());
        Assert.False(entries[1].TryGetProperty("id", out _));
        Assert.Equal("Photo", entries[1].GetProperty("name").GetString());
        Assert.Equal("image", entries[1].GetProperty("parameterType").GetString());
    }

    [Fact]
    public async Task UpdateAsync_UnversionedTemplate_RejectsBeforeWrite()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _repository.UpdateAsync(_storedTemplate, TestContext.Current.CancellationToken));

        _table.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAsync_WildcardVersion_RejectsBeforeWrite()
    {
        var template = Template.Restore(UserId, Id, "Invoice", "<Grid />", [], "*");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _repository.UpdateAsync(template, TestContext.Current.CancellationToken));

        _table.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAsync_StaleVersion_DoesNotOverwriteNewerChanges()
    {
        var token = TestContext.Current.CancellationToken;
        var current = Template.Restore(UserId, Id, "Invoice", "<Border />", [], "v1");
        _table.Setup(client => client.UpdateEntityAsync(
                It.IsAny<TemplateEntity>(), new ETag("v1"), TableUpdateMode.Replace, token))
            .ThrowsAsync(ProviderError(412)).Verifiable(Times.Once());

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.UpdateAsync(current, token));

        _table.Verify();
    }

    [Theory]
    [InlineData("EntityNotFound")]
    [InlineData("ResourceNotFound")]
    public async Task UpdateAsync_DeletedTemplate_ReportsMissing(string code)
    {
        var token = TestContext.Current.CancellationToken;
        var current = Template.Restore(UserId, Id, "Invoice", "<Border />", [], "v1");
        _table.Setup(client => client.UpdateEntityAsync(
                It.IsAny<TemplateEntity>(), new ETag("v1"), TableUpdateMode.Replace, token))
            .ThrowsAsync(ProviderError(404, code));

        await Assert.ThrowsAsync<TemplateNotFoundException>(() =>
            _repository.UpdateAsync(current, token));
    }

    [Fact]
    public async Task UpdateAsync_ExceedsStringCapacity_RejectsBeforeWrite()
    {
        var items = Enumerable.Range(1, 1000)
            .Select(i => TemplateParameter.Create($"Guest{i}", ParameterType.Text));
        var current = Template.Restore(UserId, Id, "Invoice", "<Border />", items, "v1");

        await Assert.ThrowsAsync<ParameterSizeException>(() =>
            _repository.UpdateAsync(current, TestContext.Current.CancellationToken));

        _table.VerifyNoOtherCalls();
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
    [InlineData("EntityNotFound")]
    [InlineData("ResourceNotFound")]
    public async Task DeleteAsync_MissingOwnerRead_DoesNotWrite(string code)
    {
        var token = TestContext.Current.CancellationToken;
        OwnerRead(token).ThrowsAsync(ProviderError(404, code));

        Assert.False(await _repository.DeleteAsync(UserId, Id, token));
    }

    [Theory]
    [InlineData("partition")]
    [InlineData("row")]
    [InlineData("owner")]
    public async Task DeleteAsync_CorruptOwnerRead_FailsBeforeWrite(string field)
    {
        var token = TestContext.Current.CancellationToken;
        OwnerRead(token).ReturnsAsync(Response.FromValue(CorruptRow(field), Mock.Of<Response>()));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() => _repository.DeleteAsync(UserId, Id, token));
    }

    [Fact]
    public async Task DeleteAsync_MissingTableOnOwnerRead_FailsBeforeWrite()
    {
        var token = TestContext.Current.CancellationToken;
        OwnerRead(token).ThrowsAsync(ProviderError(404, "TableNotFound"));

        await Assert.ThrowsAsync<TemplateUnavailableException>(() => _repository.DeleteAsync(UserId, Id, token));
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
                It.IsAny<TemplateEntity>(), new ETag("v1"), TableUpdateMode.Replace, token))
            : _table.Setup(client => client.DeleteEntityAsync(Partition, RowKey, default, token));

    private Task MutateAsync(bool update, CancellationToken token) =>
        update
            ? _repository.UpdateAsync(Template.Restore(UserId, Id, "Invoice", "<Grid />", [], "v1"), token)
            : _repository.DeleteAsync(UserId, Id, token);

    private bool SelectsOwnerPartition(Expression<Func<TemplateEntity, bool>> filter)
    {
        var matches = filter.Compile();
        return matches(Row()) && !matches(new TemplateEntity { PartitionKey = "other", UserId = Partition });
    }

    private IEnumerable<Page<TemplateEntity>> FailingPages()
    {
        yield return Page<TemplateEntity>.FromValues([Row()], "next", Mock.Of<Response>());
        throw ProviderError(503);
    }

    private static RequestFailedException ProviderError(int status, string code = "Unavailable") =>
        new(status, "Private provider details", code, null);

    private TemplateEntity Row() => TemplateEntity.FromTemplate(_storedTemplate);

    private TemplateEntity CorruptRow(string field)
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
