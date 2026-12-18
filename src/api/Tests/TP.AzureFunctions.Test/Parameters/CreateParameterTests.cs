using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.AzureFunctions.Parameters;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Parameters;

public sealed class CreateParameterTests
{
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly Mock<ITemplateRepository> _templates = new(MockBehavior.Strict);
    private readonly Mock<IParameterRepository> _parameters = new(MockBehavior.Strict);
    private readonly CreateParameter _function;

    public CreateParameterTests()
    {
        _function = new CreateParameter(new CreateParameterHandler(
            new FindTemplateHandler(_templates.Object), _parameters.Object));
    }

    [Theory]
    [InlineData("text", ParameterType.Text)]
    [InlineData("image", ParameterType.Image)]
    [InlineData("Text", ParameterType.Text)]
    [InlineData(" image ", ParameterType.Image)]
    [InlineData("text,image", ParameterType.Image)]
    public async Task RunAsync_ValidType_ReturnsCreatedParameter(string parameterType, ParameterType expected)
    {
        var token = TestContext.Current.CancellationToken;
        var json = JsonSerializer.Serialize(new { name = "Guest", parameterType });
        var request = HttpTestRequest.SignedIn(json, userId: _owner).Request;
        _templates.Setup(store => store.FindAsync(_owner, _templateId, token))
            .ReturnsAsync(Template.Restore(_owner, _templateId, "Event", "<Grid />"));
        _parameters.Setup(store => store.GetAsync(_owner, _templateId, token))
            .ReturnsAsync(new ParameterSnapshot(new TemplateParameters([]), null));
        _parameters.Setup(store => store.CreateAsync(_owner, _templateId, It.IsAny<TemplateParameter>(), null, token))
            .Returns(Task.CompletedTask);

        var result = await _function.RunAsync(request, _templateId.ToString("D"), token);

        var created = Assert.IsType<CreatedResult>(result);
        var parameter = Assert.IsType<ParameterResponse>(created.Value);
        Assert.Equal("Guest", parameter.Name);
        Assert.Equal(expected, parameter.ParameterType);
        Assert.Equal($"/api/templates/{_templateId:D}/parameters/{parameter.Id:D}", created.Location);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{"parameterType":"text"}""")]
    [InlineData("""{"name":null,"parameterType":"text"}""")]
    [InlineData("""{"name":"Guest"}""")]
    [InlineData("""{"name":"Guest","parameterType":null}""")]
    public async Task RunAsync_MissingOrNullField_ReturnsBadRequest(string json)
    {
        var request = HttpTestRequest.SignedIn(json, userId: _owner).Request;

        var result = await _function.RunAsync(request, _templateId.ToString("D"), TestContext.Current.CancellationToken);

        var error = Assert.IsType<ObjectResult>(result);
        Assert.Equal(400, error.StatusCode);
        Assert.Equal("parameter_invalid", Assert.IsType<ProblemDetails>(error.Value).Extensions["code"]);
        _templates.VerifyNoOtherCalls();
        _parameters.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("")]
    [InlineData("number")]
    [InlineData("1")]
    public async Task RunAsync_InvalidType_RejectsBeforeWrite(string parameterType)
    {
        var json = JsonSerializer.Serialize(new { name = "Guest", parameterType });
        var request = HttpTestRequest.SignedIn(json, userId: _owner).Request;

        await Assert.ThrowsAsync<JsonException>(() =>
            _function.RunAsync(request, _templateId.ToString("D"), TestContext.Current.CancellationToken));

        _parameters.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RunAsync_NumericType_RejectsInvalidJson()
    {
        var request = HttpTestRequest.SignedIn("""{"name":"Guest","parameterType":1}""", userId: _owner).Request;

        await Assert.ThrowsAsync<JsonException>(() =>
            _function.RunAsync(request, _templateId.ToString("D"), TestContext.Current.CancellationToken));

        _parameters.VerifyNoOtherCalls();
    }
}
