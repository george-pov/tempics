using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Parameters;

public sealed class UpdateParameterHandlerTests
{
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly TemplateParameter _photo = TemplateParameter.Create("Photo", ParameterType.Image);
    private readonly UpdateParameterHandler _handler;

    public UpdateParameterHandlerTests()
    {
        var templates = new Mock<ITemplateRepository>(MockBehavior.Strict);
        var token = TestContext.Current.CancellationToken;
        var guest = TemplateParameter.Create("Guest", ParameterType.Text);
        var template = Template.Restore(_owner, _templateId, "Greeting", "<TextBlock />", [guest, _photo], "v1");
        templates.Setup(repository => repository.FindAsync(_owner, _templateId, token))
            .ReturnsAsync(template);

        _handler = new UpdateParameterHandler(new FindTemplateHandler(templates.Object), templates.Object);
    }

    [Fact]
    public async Task HandleAsync_TakenName_RejectsBeforeWrite()
    {
        var command = new UpdateParameterCommand(_owner, _templateId, _photo.Name, " Guest ", ParameterType.Text);

        await Assert.ThrowsAsync<ParameterExistsException>(() =>
            _handler.HandleAsync(command, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task HandleAsync_MissingParameter_ReturnsNullWithoutWrite()
    {
        var command = new UpdateParameterCommand(_owner, _templateId, "photo", "Portrait", ParameterType.Text);

        Assert.Null(await _handler.HandleAsync(command, TestContext.Current.CancellationToken));
    }
}
