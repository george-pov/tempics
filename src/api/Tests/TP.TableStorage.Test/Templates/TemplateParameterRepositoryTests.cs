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

    [Theory]
    [InlineData(ParameterType.Text, "Text")]
    [InlineData(ParameterType.Image, "Image")]
    public async Task CreateAsync_DifferentCase_StoresGuidKey(ParameterType parameterType, string expected)
    {
        SetUpRows(Row(Guid.NewGuid(), "guest", "Text"));
        var parameter = TemplateParameter.Create(Guid.NewGuid(), "Guest", parameterType);
        _table.Setup(table => table.AddEntityAsync(
                It.Is<TemplateParameterEntity>(row => row.PartitionKey == Partition &&
                    row.RowKey == parameter.Id.ToString("D") && row.Name == parameter.Name &&
                    row.ParameterType == expected),
                CancellationToken.None))
            .ReturnsAsync(Mock.Of<Response>())
            .Verifiable(Times.Once());

        await _repository.CreateAsync(_userId, _templateId, parameter, CancellationToken.None);

        _table.Verify();
    }

    [Fact]
    public async Task CreateAsync_SameNameDifferentType_ThrowsConflict()
    {
        SetUpRows(Row(Guid.NewGuid(), "Guest", "Text"));
        var parameter = TemplateParameter.Create(Guid.NewGuid(), "Guest", ParameterType.Image);

        await Assert.ThrowsAsync<ParameterExistsException>(() =>
            _repository.CreateAsync(_userId, _templateId, parameter, CancellationToken.None));
    }

    [Theory]
    [InlineData("Text", ParameterType.Text)]
    [InlineData("Image", ParameterType.Image)]
    public async Task ListAsync_WithRows_ReturnsIdNameAndType(string parameterType, ParameterType expected)
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest", parameterType));

        var parameter = Assert.Single(await _repository.ListAsync(_userId, _templateId, CancellationToken.None));

        Assert.Equal(id, parameter.Id);
        Assert.Equal("Guest", parameter.Name);
        Assert.Equal(expected, parameter.ParameterType);
    }

    [Fact]
    public async Task RenameAsync_ExistingParameter_KeepsIdAndType()
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest", "Image"));
        _table.Setup(table => table.UpdateEntityAsync(
                It.Is<TemplateParameterEntity>(item => item.PartitionKey == Partition &&
                    item.RowKey == id.ToString("D") && item.Name == "Recipient" && item.ParameterType == "Image"),
                ETag.All, TableUpdateMode.Merge, CancellationToken.None))
            .ReturnsAsync(Mock.Of<Response>())
            .Verifiable(Times.Once());

        var renamed = await _repository.RenameAsync(
            _userId, _templateId, id, "Recipient", CancellationToken.None);

        Assert.True(renamed);
        _table.Verify();
    }

    [Fact]
    public async Task RenameAsync_DuplicateNewName_ThrowsConflict()
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest", "Image"), Row(Guid.NewGuid(), "Recipient", "Text"));

        await Assert.ThrowsAsync<ParameterExistsException>(() =>
            _repository.RenameAsync(_userId, _templateId, id, "Recipient", CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_DeletesMatchingRow()
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest", "Image"), Row(Guid.NewGuid(), "Recipient", "Text"));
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
                null, It.Is<IEnumerable<string>>(columns => columns.Contains("ParameterType")),
                CancellationToken.None))
            .Returns(AsyncPageable<TemplateParameterEntity>.FromPages(
                [Page<TemplateParameterEntity>.FromValues(rows, null, Mock.Of<Response>())]));
    }

    private bool SelectsPartition(Expression<Func<TemplateParameterEntity, bool>> filter)
    {
        var matches = filter.Compile();
        var row = Row(Guid.Empty, "Guest", "Text");
        var matchesOwner = matches(row);
        row.PartitionKey = "other";
        return matchesOwner && !matches(row);
    }

    private TemplateParameterEntity Row(Guid id, string name, string parameterType) => new()
    {
        PartitionKey = Partition,
        RowKey = id.ToString("D"),
        Name = name,
        ParameterType = parameterType
    };
}
