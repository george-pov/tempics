using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TP.Application.Parameters;
using TP.Application.Templates;
using TP.AzureFunctions.Parameters;
using TP.Domain.Templates;
using Xunit;

namespace TP.AzureFunctions.Test.Parameters;

public sealed class RenameParameterTests
{
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Guid _templateId = Guid.NewGuid();
    private readonly Guid _parameterId = Guid.NewGuid();
    private readonly Mock<ITemplateRepository> _templates = new(MockBehavior.Strict);
    private readonly Mock<IParameterRepository> _parameters = new(MockBehavior.Strict);
    private readonly RenameParameter _function;

    public RenameParameterTests()
    {
        _function = new RenameParameter(new RenameParameterHandler(
            new FindTemplateHandler(_templates.Object), _parameters.Object));
    }

    [Fact]
    public async Task RunAsync_NameOnly_RenamesParameter()
    {
        var token = TestContext.Current.CancellationToken;
        var request = HttpTestRequest.SignedIn("""{"name":" Portrait "}""", userId: _owner).Request;
        _templates.Setup(store => store.FindAsync(_owner, _templateId, token))
            .ReturnsAsync(Template.Restore(_owner, _templateId, "Event", "<Grid />"));
        var photo = TemplateParameter.Create(_parameterId, "Photo", ParameterType.Image);
        _parameters.Setup(store => store.GetAsync(_owner, _templateId, token))
            .ReturnsAsync(new ParameterSnapshot(new TemplateParameters([photo]), "v1"));
        _parameters.Setup(store => store.RenameAsync(_owner, _templateId,
                It.Is<TemplateParameter>(item => item.Id == _parameterId && item.Name == "Portrait" &&
                    item.ParameterType == ParameterType.Image), "v1", token))
            .ReturnsAsync(true).Verifiable(Times.Once());

        var result = await _function.RunAsync(request, _templateId.ToString("D"), _parameterId.ToString("D"), token);

        Assert.IsType<NoContentResult>(result);
        _parameters.Verify();
    }

    [Fact]
    public async Task RunAsync_TypeIncluded_RejectsTypeChange()
    {
        var request = HttpTestRequest.SignedIn("""{"name":"Portrait","parameterType":"text"}""", userId: _owner).Request;

        await Assert.ThrowsAsync<JsonException>(() => _function.RunAsync(
            request, _templateId.ToString("D"), _parameterId.ToString("D"), TestContext.Current.CancellationToken));

        _parameters.VerifyNoOtherCalls();
    }
}
