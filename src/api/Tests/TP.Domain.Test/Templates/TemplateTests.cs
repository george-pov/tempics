using TP.Domain.Templates;
using Xunit;

namespace TP.Domain.Test.Templates;

public sealed class TemplateTests
{
    [Fact]
    public void Create_OversizedWhitespace_RejectsSizeFirst()
    {
        var axaml = new string(' ', 32_769);

        var error = Assert.Throws<TemplateFieldException>(() =>
            Template.Create(Guid.NewGuid(), Guid.NewGuid(), "Invitation", axaml));

        Assert.Equal(TemplateFieldError.TemplateTooLarge, error.Error);
    }

    [Fact]
    public void Restore_LegacyFields_PreservesStoredValues()
    {
        const string name = "Invitation!";
        var axaml = "<Border />".PadRight(32_769);

        var template = Template.Restore(Guid.NewGuid(), Guid.NewGuid(), name, axaml);

        Assert.Equal(name, template.Name);
        Assert.Equal(axaml, template.Axaml);
    }
}
