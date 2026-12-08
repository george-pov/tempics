using Azure;
using Azure.Data.Tables;
using Moq;
using TP.TableStorage.Templates;
using Xunit;

namespace TP.TableStorage.Test.Templates;

public sealed class TemplateParameterRepositoryTests
{
    private readonly Mock<TableClient> _table = new(MockBehavior.Strict);
    private readonly TemplateParameterRepository _repository;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly Guid _setId = Guid.NewGuid();

    public TemplateParameterRepositoryTests()
    {
        _repository = new TemplateParameterRepository(_table.Object);
    }

    [Fact]
    public async Task CreateAsync_WithNames_StagesOneBatch()
    {
        List<TableTransactionAction> submitted = [];
        _table.Setup(table => table.SubmitTransactionAsync(
                It.IsAny<IEnumerable<TableTransactionAction>>(), CancellationToken.None))
            .Callback<IEnumerable<TableTransactionAction>, CancellationToken>(
                (actions, _) => submitted.AddRange(actions))
            .ReturnsAsync(Mock.Of<Response<IReadOnlyList<Response>>>());

        await _repository.CreateAsync(_userId, _templateId, _setId, ["Greeting", "Guest"], CancellationToken.None);

        Assert.Equal(2, submitted.Count);
        AssertRow(Assert.Single(submitted, action => action.Entity.RowKey == $"{_setId:D}-Greeting"), "Greeting");
        AssertRow(Assert.Single(submitted, action => action.Entity.RowKey == $"{_setId:D}-Guest"), "Guest");
        _table.Verify(table => table.SubmitTransactionAsync(
            It.IsAny<IEnumerable<TableTransactionAction>>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ListAsync_WithRows_ReturnsNames()
    {
        SetUpRows([Row("Guest"), Row("Greeting")]);

        var names = await _repository.ListAsync(_userId, _templateId, _setId, CancellationToken.None);

        Assert.Equal(2, names.Count);
        Assert.Contains("Greeting", names);
        Assert.Contains("Guest", names);
    }

    [Fact]
    public async Task DeleteAsync_MissingSet_CompletesWithoutWriting()
    {
        SetUpRows([]);

        await _repository.DeleteAsync(_userId, _templateId, _setId, CancellationToken.None);
    }

    [Fact]
    public async Task DeleteAsync_ExistingSet_DeletesItsRowsInOneBatch()
    {
        var row = Row("Guest");
        SetUpRows([row]);
        _table.Setup(table => table.SubmitTransactionAsync(
                It.Is<IEnumerable<TableTransactionAction>>(actions =>
                    actions.Count() == 1 &&
                    actions.First().ActionType == TableTransactionActionType.Delete &&
                    actions.First().Entity == row),
                CancellationToken.None))
            .ReturnsAsync(Mock.Of<Response<IReadOnlyList<Response>>>())
            .Verifiable(Times.Once());

        await _repository.DeleteAsync(_userId, _templateId, _setId, CancellationToken.None);

        _table.Verify();
    }

    private void SetUpRows(TemplateParameterEntity[] rows)
    {
        var filter = $"PartitionKey eq '{_userId:D}-{_templateId:D}' and RowKey ge '{_setId:D}-' and RowKey lt '{_setId:D}.'";
        _table.Setup(table => table.QueryAsync<TemplateParameterEntity>(
                filter, null, null, CancellationToken.None))
            .Returns(AsyncPageable<TemplateParameterEntity>.FromPages(
                [Page<TemplateParameterEntity>.FromValues(rows, null, Mock.Of<Response>())]));
    }

    private void AssertRow(TableTransactionAction action, string name)
    {
        Assert.Equal(TableTransactionActionType.Add, action.ActionType);
        var row = Assert.IsType<TemplateParameterEntity>(action.Entity);
        Assert.Equal($"{_userId:D}-{_templateId:D}", row.PartitionKey);
        Assert.Equal(name, row.Name);
    }

    private TemplateParameterEntity Row(string name) => new()
    {
        PartitionKey = $"{_userId:D}-{_templateId:D}",
        RowKey = $"{_setId:D}-{name}",
        Name = name
    };
}
