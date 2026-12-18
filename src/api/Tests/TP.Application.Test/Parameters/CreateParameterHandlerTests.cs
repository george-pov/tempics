using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.Domain.Templates;
using Xunit;

namespace TP.Application.Test.Parameters;

public sealed class CreateParameterHandlerTests
{
    private readonly Mock<ITemplateRepository> _templates = new(MockBehavior.Strict);
    private readonly Mock<IParameterRepository> _parameters = new(MockBehavior.Strict);
    private readonly CreateParameterHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();

    public CreateParameterHandlerTests()
    {
        _handler = new CreateParameterHandler(new FindTemplateHandler(_templates.Object), _parameters.Object);
    }

    [Theory]
    [InlineData(ParameterType.Text)]
    [InlineData(ParameterType.Image)]
    public async Task HandleAsync_OwnedTemplate_StoresParameter(ParameterType parameterType)
    {
        _templates.Setup(repository => repository.FindAsync(_userId, _templateId, CancellationToken.None))
            .ReturnsAsync(Template.Restore(_userId, _templateId, "Greeting", "<TextBlock />"));
        _parameters.Setup(repository => repository.GetAsync(_userId, _templateId, CancellationToken.None))
            .ReturnsAsync(new ParameterSnapshot(new TemplateParameters([]), "v1"));
        _parameters.Setup(repository => repository.CreateAsync(
                _userId, _templateId,
                It.Is<TemplateParameter>(parameter =>
                    parameter.Id != Guid.Empty && parameter.Name == "Guest_1" &&
                    parameter.ParameterType == parameterType),
                "v1", CancellationToken.None))
            .Returns(Task.CompletedTask)
            .Verifiable(Times.Once());

        var parameter = await _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "  Guest_1  ", parameterType), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, parameter.Id);
        Assert.Equal("Guest_1", parameter.Name);
        Assert.Equal(parameterType, parameter.ParameterType);
        _parameters.Verify();
    }

    [Fact]
    public async Task HandleAsync_FifthImage_RejectsBeforeWrite()
    {
        var images = Enumerable.Range(1, 4)
            .Select(i => TemplateParameter.Create(Guid.NewGuid(), $"Photo{i}", ParameterType.Image));
        var token = TestContext.Current.CancellationToken;
        _templates.Setup(repository => repository.FindAsync(_userId, _templateId, token))
            .ReturnsAsync(Template.Restore(_userId, _templateId, "Greeting", "<TextBlock />"));
        _parameters.Setup(repository => repository.GetAsync(_userId, _templateId, token))
            .ReturnsAsync(new ParameterSnapshot(new TemplateParameters(images), "v1"));
        var command = new CreateParameterCommand(_userId, _templateId, "Portrait", ParameterType.Image);

        await Assert.ThrowsAsync<ParameterLimitException>(() => _handler.HandleAsync(command, token));

        _parameters.Verify(repository => repository.GetAsync(_userId, _templateId, token), Times.Once);
        _parameters.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_UndefinedType_RejectsBeforeWrite()
    {
        await Assert.ThrowsAsync<ParameterInputException>(() => _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "Guest", (ParameterType)99), CancellationToken.None));

        _parameters.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_InternalSpace_RejectsBeforeWrite()
    {
        await Assert.ThrowsAsync<ParameterInputException>(() => _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "Guest Name", ParameterType.Text), CancellationToken.None));

        _parameters.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_UnownedTemplate_RejectsWithoutWrite()
    {
        _templates.Setup(repository => repository.FindAsync(_userId, _templateId, CancellationToken.None))
            .ReturnsAsync((Template?)null);

        await Assert.ThrowsAsync<TemplateNotFoundException>(() => _handler.HandleAsync(
            new CreateParameterCommand(_userId, _templateId, "Guest", ParameterType.Image), CancellationToken.None));

        _parameters.VerifyNoOtherCalls();
    }
}
