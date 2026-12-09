using System.Linq.Expressions;
using Azure;
using Azure.Data.Tables;
using Moq;
using TP.Application.Parameters;
using TP.Domain.Templates;
using TP.TableStorage.Templates;
using Xunit;

namespace TP.TableStorage.Test.Templates;

public sealed class TemplateParameterRepositoryTests
{
    private readonly Mock<TableClient> _table = new(MockBehavior.Strict);
    private readonly TemplateParameterRepository _repository;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private string Partition => $"{_userId:D}-{_templateId:D}";

    public TemplateParameterRepositoryTests()
    {
        _repository = new TemplateParameterRepository(_table.Object);
    }

    [Fact]
    public async Task CreateAsync_DifferentCase_StoresGuidKey()
    {
        SetUpRows(Row(Guid.NewGuid(), "guest"));
        var parameter = TemplateParameter.Create(Guid.NewGuid(), "Guest");
        _table.Setup(table => table.AddEntityAsync(
                It.Is<TemplateParameterEntity>(row => row.PartitionKey == Partition &&
                    row.RowKey == parameter.Id.ToString("D") && row.Name == parameter.Name),
                CancellationToken.None))
            .ReturnsAsync(Mock.Of<Response>())
            .Verifiable(Times.Once());

        await _repository.CreateAsync(_userId, _templateId, parameter, CancellationToken.None);

        _table.Verify();
    }

    [Fact]
    public async Task CreateAsync_DuplicateLegacyName_ThrowsConflict()
    {
        SetUpRows(Row($"{_templateId:D}-Guest", "Guest"));
        var parameter = TemplateParameter.Create(Guid.NewGuid(), "Guest");

        await Assert.ThrowsAsync<ParameterExistsException>(() =>
            _repository.CreateAsync(_userId, _templateId, parameter, CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_WithRows_ReturnsIdAndName()
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest"));

        var parameter = Assert.Single(await _repository.ListAsync(_userId, _templateId, CancellationToken.None));

        Assert.Equal(id, parameter.Id);
        Assert.Equal("Guest", parameter.Name);
    }

    [Fact]
    public async Task RenameAsync_ExistingParameter_KeepsIdAndRowKey()
    {
        var key = Guid.NewGuid().ToString("D");
        var row = Row(key, "Guest");
        SetUpRows(row);
        var original = Assert.Single(await _repository.ListAsync(_userId, _templateId, CancellationToken.None));
        _table.Setup(table => table.UpdateEntityAsync(
                It.Is<TemplateParameterEntity>(item => item.PartitionKey == Partition &&
                    item.RowKey == key && item.Name == "Recipient"),
                ETag.All, TableUpdateMode.Merge, CancellationToken.None))
            .ReturnsAsync(Mock.Of<Response>())
            .Verifiable(Times.Once());

        var renamed = await _repository.RenameAsync(
            _userId, _templateId, TemplateParameter.Create(original.Id, "Recipient"), CancellationToken.None);

        Assert.True(renamed);
        _table.Verify();
        var result = Assert.Single(await _repository.ListAsync(_userId, _templateId, CancellationToken.None));
        Assert.Equal(original.Id, result.Id);
        Assert.Equal("Recipient", result.Name);
    }

    [Fact]
    public async Task RenameAsync_DuplicateNewName_ThrowsConflict()
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest"), Row(Guid.NewGuid(), "Recipient"));
        var parameter = TemplateParameter.Create(id, "Recipient");

        await Assert.ThrowsAsync<ParameterExistsException>(() =>
            _repository.RenameAsync(_userId, _templateId, parameter, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_DeletesMatchingRow()
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest"), Row(Guid.NewGuid(), "Recipient"));
        _table.Setup(table => table.DeleteEntityAsync(Partition, id.ToString("D"), default, CancellationToken.None))
            .ReturnsAsync(Mock.Of<Response>())
            .Verifiable(Times.Once());

        Assert.True(await _repository.DeleteAsync(_userId, _templateId, id, CancellationToken.None));
        _table.Verify();
    }

    private void SetUpRows(params TemplateParameterEntity[] rows)
    {
        _table.Setup(table => table.QueryAsync(
                It.Is<Expression<Func<TemplateParameterEntity, bool>>>(filter => SelectsPartition(filter)),
                null, It.IsAny<IEnumerable<string>>(), CancellationToken.None))
            .Returns(AsyncPageable<TemplateParameterEntity>.FromPages(
                [Page<TemplateParameterEntity>.FromValues(rows, null, Mock.Of<Response>())]));
    }

    private bool SelectsPartition(Expression<Func<TemplateParameterEntity, bool>> filter)
    {
        var matches = filter.Compile();
        return matches(Row(Guid.Empty, "Guest")) &&
            !matches(new TemplateParameterEntity { PartitionKey = "other", RowKey = "other", Name = "Guest" });
    }

    private TemplateParameterEntity Row(Guid id, string name) => Row(id.ToString("D"), name);

    private TemplateParameterEntity Row(string key, string name) => new()
    {
        PartitionKey = Partition,
        RowKey = key,
        Name = name
    };
}
