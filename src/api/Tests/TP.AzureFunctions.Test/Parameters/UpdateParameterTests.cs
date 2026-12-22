using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.AzureFunctions.Parameters;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Parameters;

public sealed class UpdateParameterTests
{
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly Mock<ITemplateRepository> _templates = new(MockBehavior.Strict);
    private readonly UpdateParameter _function;

    public UpdateParameterTests()
    {
        _function = new UpdateParameter(new UpdateParameterHandler(
            new FindTemplateHandler(_templates.Object), _templates.Object));
    }

    [Fact]
    public void RunAsync_Trigger_UsesParameterName() =>
        HttpTriggerAssert.Matches<UpdateParameter>(
            nameof(UpdateParameter.RunAsync), "put", "templates/{templateId}/parameters/{parameterName}");

    [Theory]
    [InlineData("""{"name":" Portrait "}""", "Portrait", ParameterType.Image)]
    [InlineData("""{"name":"Photo","parameterType":"text"}""", "Photo", ParameterType.Text)]
    [InlineData("""{"name":" Caption ","parameterType":"text"}""", "Caption", ParameterType.Text)]
    public async Task RunAsync_ValidEdit_UpdatesSameParameter(string json, string name, ParameterType type)
    {
        var token = TestContext.Current.CancellationToken;
        var request = HttpTestRequest.SignedIn(json, userId: _owner).Request;
        var photo = TemplateParameter.Create("Photo", ParameterType.Image);
        var template = Template.Restore(_owner, _templateId, "Event", "<Grid />", [photo], "v1");
        _templates.Setup(store => store.FindAsync(_owner, _templateId, token))
            .ReturnsAsync(template);
        _templates.Setup(store => store.UpdateAsync(template, token))
            .Returns(Task.CompletedTask).Verifiable(Times.Once());

        var result = await _function.RunAsync(request, _templateId.ToString("D"), "Photo", token);

        var response = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(new ParameterResponse(name, type), response.Value);
        var updated = Assert.Single(template.Parameters);
        Assert.Equal(name, updated.Name);
        Assert.Equal(type, updated.ParameterType);
        _templates.Verify();
    }

    [Fact]
    public async Task RunAsync_MissingParameter_ReturnsNotFound()
    {
        var token = TestContext.Current.CancellationToken;
        var request = HttpTestRequest.SignedIn("""{"name":"Portrait"}""", userId: _owner).Request;
        var template = Template.Restore(_owner, _templateId, "Event", "<Grid />", [], "v1");
        _templates.Setup(store => store.FindAsync(_owner, _templateId, token)).ReturnsAsync(template);

        var result = await _function.RunAsync(request, _templateId.ToString("D"), "Photo", token);

        Assert.Equal(404, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Theory]
    [InlineData("""{"name":"Portrait","parameterType":"number"}""")]
    [InlineData("""{"name":"Portrait","parameterType":1}""")]
    public async Task RunAsync_InvalidType_RejectsBeforeWrite(string json)
    {
        var request = HttpTestRequest.SignedIn(json, userId: _owner).Request;

        await Assert.ThrowsAsync<JsonException>(() => _function.RunAsync(
            request, _templateId.ToString("D"), "Photo", TestContext.Current.CancellationToken));

        _templates.VerifyNoOtherCalls();
    }
}
