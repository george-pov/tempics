using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Parameters;

public sealed class CreateParameterHandlerTests
{
    private readonly Mock<ITemplateRepository> _templates = new(MockBehavior.Strict);
    private readonly CreateParameterHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();

    public CreateParameterHandlerTests()
    {
        _handler = new CreateParameterHandler(new FindTemplateHandler(_templates.Object), _templates.Object);
    }

    [Theory]
    [InlineData(ParameterType.Text)]
    [InlineData(ParameterType.Image)]
    public async Task HandleAsync_OwnedTemplate_StoresParameter(ParameterType parameterType)
    {
        var template = Template.Restore(_userId, _templateId, "Greeting", "<TextBlock />", [], "v1");
        _templates.Setup(repository => repository.FindAsync(_userId, _templateId, CancellationToken.None))
            .ReturnsAsync(template);
        _templates.Setup(repository => repository.UpdateAsync(template, CancellationToken.None))
            .Returns(Task.CompletedTask)
            .Verifiable(Times.Once());

        var parameter = await _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "  Guest_1  ", parameterType), CancellationToken.None);

        Assert.Equal("Guest_1", parameter.Name);
        Assert.Equal(parameterType, parameter.ParameterType);
        Assert.Same(parameter, Assert.Single(template.Parameters));
        _templates.Verify();
    }

    [Fact]
    public async Task HandleAsync_FifthImage_RejectsBeforeWrite()
    {
        var images = Enumerable.Range(1, 4)
            .Select(i => TemplateParameter.Create($"Photo{i}", ParameterType.Image));
        var token = TestContext.Current.CancellationToken;
        var template = Template.Restore(_userId, _templateId, "Greeting", "<TextBlock />", images, "v1");
        _templates.Setup(repository => repository.FindAsync(_userId, _templateId, token))
            .ReturnsAsync(template);
        var command = new CreateParameterCommand(_userId, _templateId, "Portrait", ParameterType.Image);

        await Assert.ThrowsAsync<ParameterLimitException>(() => _handler.HandleAsync(command, token));

        Assert.Equal(4, template.Parameters.Count);
    }

    [Fact]
    public async Task HandleAsync_UndefinedType_RejectsBeforeWrite()
    {
        await Assert.ThrowsAsync<ParameterInputException>(() => _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "Guest", (ParameterType)99), CancellationToken.None));

        _templates.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_InternalSpace_RejectsBeforeWrite()
    {
        await Assert.ThrowsAsync<ParameterInputException>(() => _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "Guest Name", ParameterType.Text), CancellationToken.None));

        _templates.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_UnownedTemplate_RejectsWithoutWrite()
    {
        _templates.Setup(repository => repository.FindAsync(_userId, _templateId, CancellationToken.None))
            .ReturnsAsync((Template?)null);

        await Assert.ThrowsAsync<TemplateNotFoundException>(() => _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "Guest", ParameterType.Image), CancellationToken.None));

        _templates.Verify(repository => repository.FindAsync(_userId, _templateId, CancellationToken.None), Times.Once);
        _templates.VerifyNoOtherCalls();
    }
}
