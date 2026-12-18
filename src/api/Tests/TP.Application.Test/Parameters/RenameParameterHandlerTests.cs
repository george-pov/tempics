using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Parameters;

public sealed class RenameParameterHandlerTests
{
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly TemplateParameter _photo = TemplateParameter.Create(Guid.NewGuid(), "Photo", ParameterType.Image);
    private readonly RenameParameterHandler _handler;

    public RenameParameterHandlerTests()
    {
        var templates = new Mock<ITemplateRepository>(MockBehavior.Strict);
        var parameters = new Mock<IParameterRepository>(MockBehavior.Strict);
        var token = TestContext.Current.CancellationToken;
        var guest = TemplateParameter.Create(Guid.NewGuid(), "Guest", ParameterType.Text);
        templates.Setup(repository => repository.FindAsync(_owner, _templateId, token))
            .ReturnsAsync(Template.Restore(_owner, _templateId, "Greeting", "<TextBlock />"));
        parameters.Setup(repository => repository.GetAsync(_owner, _templateId, token))
            .ReturnsAsync(new ParameterSnapshot(new TemplateParameters([guest, _photo]), "v1"));

        _handler = new RenameParameterHandler(new FindTemplateHandler(templates.Object), parameters.Object);
    }

    [Fact]
    public async Task HandleAsync_TakenName_RejectsBeforeWrite()
    {
        var command = new RenameParameterCommand(_owner, _templateId, _photo.Id, " Guest ");

        await Assert.ThrowsAsync<ParameterExistsException>(() =>
            _handler.HandleAsync(command, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task HandleAsync_MissingParameter_ReturnsFalseWithoutWrite()
    {
        var command = new RenameParameterCommand(_owner, _templateId, Guid.NewGuid(), "Portrait");

        Assert.False(await _handler.HandleAsync(command, TestContext.Current.CancellationToken));
    }
}
