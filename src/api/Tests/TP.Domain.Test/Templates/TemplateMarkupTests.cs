using TP.Domain.Templates;
using Xunit;

namespace TP.Domain.Test.Templates;

public sealed class TemplateMarkupTests
{
    [Fact]
    public void Parse_AtUtf16Limit_PreservesExactText()
    {
        var axaml = " " + string.Concat(Enumerable.Repeat("\U0001F642", 16_383)) + " ";

        var markup = TemplateMarkup.Parse(axaml);

        Assert.Equal(axaml, markup.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \t\r\n  ")]
    public void Parse_BlankMarkup_RejectsEmptyTemplate(string? axaml)
    {
        var error = Assert.Throws<TemplateFieldException>(() => TemplateMarkup.Parse(axaml));

        Assert.Equal(TemplateFieldError.EmptyTemplate, error.Error);
    }

    [Theory]
    [InlineData('a')]
    [InlineData(' ')]
    public void Parse_AboveUtf16Limit_RejectsSizeFirst(char character)
    {
        var axaml = new string(character, 32_769);

        var error = Assert.Throws<TemplateFieldException>(() => TemplateMarkup.Parse(axaml));

        Assert.Equal(TemplateFieldError.TemplateTooLarge, error.Error);
    }
}
