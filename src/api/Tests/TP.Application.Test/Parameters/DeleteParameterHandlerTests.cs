using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Parameters;

public sealed class DeleteParameterHandlerTests
{
    private readonly Mock<ITemplateRepository> _templates = new(MockBehavior.Strict);
    private readonly TemplateParameter _guest = TemplateParameter.Create("Guest", ParameterType.Text);
    private readonly TemplateParameter _photo = TemplateParameter.Create("Photo", ParameterType.Image);
    private readonly Template _template;
    private readonly DeleteParameterHandler _handler;

    public DeleteParameterHandlerTests()
    {
        _template = Template.Restore(
            Guid.NewGuid(), Guid.NewGuid(), "Greeting", "<Grid />", [_guest, _photo], "v1");
        _templates.Setup(store => store.FindAsync(_template.UserId, _template.Id, TestContext.Current.CancellationToken))
            .ReturnsAsync(_template);
        _handler = new DeleteParameterHandler(new FindTemplateHandler(_templates.Object), _templates.Object);
    }

    [Fact]
    public async Task HandleAsync_ExistingParameter_SavesRemainingDefinitions()
    {
        var token = TestContext.Current.CancellationToken;
        var command = new DeleteParameterCommand(_template.UserId, _template.Id, _photo.Name);
        _templates.Setup(store => store.UpdateAsync(_template, token))
            .Returns(Task.CompletedTask).Verifiable(Times.Once());

        Assert.True(await _handler.HandleAsync(command, token));

        Assert.Same(_guest, Assert.Single(_template.Parameters));
        _templates.Verify();
    }

    [Fact]
    public async Task HandleAsync_MissingParameter_ReturnsFalseWithoutWrite()
    {
        var command = new DeleteParameterCommand(_template.UserId, _template.Id, "guest");

        Assert.False(await _handler.HandleAsync(command, TestContext.Current.CancellationToken));
    }
}
