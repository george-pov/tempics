using System.Linq.Expressions;
using Azure;
using Azure.Data.Tables;
using Moq;
using TP.Application.Templates;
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
    public async Task CreateAsync_FirstWrite_AddsVersionAndParameter(ParameterType parameterType, string expected)
    {
        var parameter = TemplateParameter.Create(Guid.NewGuid(), "Guest", parameterType);
        var actions = CaptureWrite();

        await _repository.CreateAsync(_userId, _templateId, parameter, null, CancellationToken.None);

        Assert.Collection(actions,
            guard =>
            {
                Assert.Equal(TableTransactionActionType.Add, guard.ActionType);
                Assert.Equal(Partition, guard.Entity.PartitionKey);
                Assert.Equal("!version", guard.Entity.RowKey);
            },
            change =>
            {
                Assert.Equal(TableTransactionActionType.Add, change.ActionType);
                var row = Assert.IsType<TemplateParameterEntity>(change.Entity);
                Assert.Equal(Partition, row.PartitionKey);
                Assert.Equal(parameter.Id.ToString("D"), row.RowKey);
                Assert.Equal(parameter.Name, row.Name);
                Assert.Equal(expected, row.ParameterType);
            });
    }

    [Theory]
    [InlineData(409, null)]
    [InlineData(412, "stale")]
    public async Task CreateAsync_ConcurrentWrite_DoesNotRetry(int status, string? version)
    {
        var parameter = TemplateParameter.Create(Guid.NewGuid(), "Guest", ParameterType.Image);
        _table.Setup(table => table.SubmitTransactionAsync(
                It.IsAny<IEnumerable<TableTransactionAction>>(), CancellationToken.None))
            .ThrowsAsync(new RequestFailedException(status, "Concurrent write"))
            .Verifiable(Times.Once());

        await Assert.ThrowsAsync<TemplateUnavailableException>(() =>
            _repository.CreateAsync(_userId, _templateId, parameter, version, CancellationToken.None));

        _table.Verify();
    }

    [Theory]
    [InlineData("Text", ParameterType.Text)]
    [InlineData("Image", ParameterType.Image)]
    public async Task GetAsync_OlderPartition_RestoresWithoutVersion(string parameterType, ParameterType expected)
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest", parameterType));

        var snapshot = await _repository.GetAsync(_userId, _templateId, CancellationToken.None);

        Assert.Null(snapshot.Version);
        var parameter = Assert.Single(snapshot.Parameters.Items);
        Assert.Equal(id, parameter.Id);
        Assert.Equal("Guest", parameter.Name);
        Assert.Equal(expected, parameter.ParameterType);
    }

    [Fact]
    public async Task GetAsync_VersionRow_ReturnsVersionSeparately()
    {
        var marker = Row(Guid.Empty, "", "");
        marker.RowKey = "!version";
        marker.ETag = new ETag("version1");
        SetUpRows(marker, Row(Guid.NewGuid(), "Photo", "Image"));

        var snapshot = await _repository.GetAsync(_userId, _templateId, CancellationToken.None);

        Assert.Equal("version1", snapshot.Version);
        Assert.Equal("Photo", Assert.Single(snapshot.Parameters.Items).Name);
    }

    [Fact]
    public async Task RenameAsync_ExistingParameter_RequiresMatchingVersion()
    {
        var parameter = TemplateParameter.Create(Guid.NewGuid(), "Recipient", ParameterType.Image);
        var actions = CaptureWrite();

        var renamed = await _repository.RenameAsync(
            _userId, _templateId, parameter, "version1", CancellationToken.None);

        Assert.True(renamed);
        Assert.Collection(actions,
            guard =>
            {
                Assert.Equal(TableTransactionActionType.UpdateReplace, guard.ActionType);
                Assert.Equal(Partition, guard.Entity.PartitionKey);
                Assert.Equal("!version", guard.Entity.RowKey);
                Assert.Equal(new ETag("version1"), guard.ETag);
            },
            change =>
            {
                Assert.Equal(TableTransactionActionType.UpdateMerge, change.ActionType);
                var row = Assert.IsType<TemplateParameterEntity>(change.Entity);
                Assert.Equal(Partition, row.PartitionKey);
                Assert.Equal(parameter.Id.ToString("D"), row.RowKey);
                Assert.Equal("Recipient", row.Name);
                Assert.Equal("Image", row.ParameterType);
            });
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_DeletesMatchingRow()
    {
        var id = Guid.NewGuid();
        SetUpRows(Row(id, "Guest", "Image"), Row(Guid.NewGuid(), "Recipient", "Text"));
        var actions = CaptureWrite();

        var deleted = await _repository.DeleteAsync(_userId, _templateId, id, CancellationToken.None);

        Assert.True(deleted);
        var change = Assert.Single(actions, action => action.ActionType == TableTransactionActionType.Delete);
        Assert.Equal(Partition, change.Entity.PartitionKey);
        Assert.Equal(id.ToString("D"), change.Entity.RowKey);
    }

    private List<TableTransactionAction> CaptureWrite()
    {
        var actions = new List<TableTransactionAction>();
        _table.Setup(table => table.SubmitTransactionAsync(
                It.IsAny<IEnumerable<TableTransactionAction>>(), CancellationToken.None))
            .Callback<IEnumerable<TableTransactionAction>, CancellationToken>((batch, _) => actions.AddRange(batch))
            .ReturnsAsync(Mock.Of<Response<IReadOnlyList<Response>>>());
        return actions;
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
