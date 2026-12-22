using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.AzureFunctions.Parameters;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Parameters;

public sealed class DeleteParameterTests
{
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly Mock<ITemplateRepository> _templates = new(MockBehavior.Strict);
    private readonly DeleteParameter _function;

    public DeleteParameterTests()
    {
        _function = new DeleteParameter(new DeleteParameterHandler(
            new FindTemplateHandler(_templates.Object), _templates.Object));
    }

    [Fact]
    public void RunAsync_Trigger_UsesParameterName() =>
        HttpTriggerAssert.Matches<DeleteParameter>(
            nameof(DeleteParameter.RunAsync), "delete", "templates/{templateId}/parameters/{parameterName}");

    [Fact]
    public async Task RunAsync_CaseDistinctNames_DeletesExactMatch()
    {
        var token = TestContext.Current.CancellationToken;
        var request = HttpTestRequest.SignedIn(userId: _owner).Request;
        var guest = TemplateParameter.Create("Guest", ParameterType.Text);
        var other = TemplateParameter.Create("guest", ParameterType.Image);
        var template = Template.Restore(_owner, _templateId, "Event", "<Grid />", [guest, other], "v1");
        _templates.Setup(store => store.FindAsync(_owner, _templateId, token)).ReturnsAsync(template);
        _templates.Setup(store => store.UpdateAsync(template, token)).Returns(Task.CompletedTask).Verifiable(Times.Once());

        var result = await _function.RunAsync(request, _templateId.ToString("D"), "guest", token);

        Assert.IsType<NoContentResult>(result);
        Assert.Same(guest, Assert.Single(template.Parameters));
        _templates.Verify();
    }

    [Theory]
    [InlineData(" Guest ")]
    [InlineData("Guest-1")]
    public async Task RunAsync_InvalidName_RejectsBeforeLookup(string name)
    {
        var request = HttpTestRequest.SignedIn(userId: _owner).Request;

        var result = await _function.RunAsync(
            request, _templateId.ToString("D"), name, TestContext.Current.CancellationToken);

        Assert.Equal(400, Assert.IsType<ObjectResult>(result).StatusCode);
        _templates.VerifyNoOtherCalls();
    }
}
