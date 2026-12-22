using TP.Domain.Templates;
using Xunit;

namespace TP.Domain.Test.Templates;

public sealed class TemplateParameterTests
{
    [Fact]
    public void Restore_PaddedName_RejectsInsteadOfTrimming()
    {
        Assert.Throws<ParameterInputException>(() => TemplateParameter.Restore(" Guest ", ParameterType.Text));
    }
}
