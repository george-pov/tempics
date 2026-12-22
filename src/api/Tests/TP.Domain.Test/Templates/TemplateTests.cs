using TP.Domain.Templates;
using Xunit;

namespace TP.Domain.Test.Templates;

public sealed class TemplateTests
{
    private readonly TemplateParameter _guest = Text("Guest");
    private readonly TemplateParameter _photo = Image("Photo");
    private readonly Template _template;

    public TemplateTests()
    {
        _template = Restore([_guest, _photo]);
    }

    [Fact]
    public void Create_NewTemplate_HasIndependentParametersAndNoVersion()
    {
        var userId = Guid.NewGuid();
        var first = Template.Create(userId, Guid.NewGuid(), "First", "<Grid />");
        first.AddParameter(_guest);

        var second = Template.Create(userId, Guid.NewGuid(), "Second", "<Grid />");

        Assert.Empty(second.Parameters);
        Assert.Null(second.Version);
    }

    [Fact]
    public void Create_OversizedWhitespace_RejectsSizeFirst()
    {
        var axaml = new string(' ', 32_769);

        var error = Assert.Throws<TemplateInputException>(() =>
            Template.Create(Guid.NewGuid(), Guid.NewGuid(), "Invitation", axaml));

        Assert.Equal(TemplateInputError.TemplateTooLarge, error.Error);
    }

    [Fact]
    public void Update_ValidFields_ChangesNameAndMarkupTogether()
    {
        var template = Template.Restore(Guid.NewGuid(), Guid.NewGuid(), "Old", "<Grid />", [], "v1");

        template.Update(" New ", "  <Border />  ");

        Assert.Equal("New", template.Name);
        Assert.Equal("  <Border />  ", template.Axaml);
    }

    [Fact]
    public void Update_InvalidMarkup_PreservesBothFields()
    {
        var template = Template.Create(Guid.NewGuid(), Guid.NewGuid(), "Old", "<Grid />");

        Assert.Throws<TemplateInputException>(() => template.Update("New", "  "));

        Assert.Equal("Old", template.Name);
        Assert.Equal("<Grid />", template.Axaml);
    }

    [Fact]
    public void Restore_LegacyFields_PreservesStoredValues()
    {
        const string name = "Invitation!";
        var axaml = "<Border />".PadRight(32_769);

        var photo = TemplateParameter.Create("Photo", ParameterType.Image);
        var template = Template.Restore(Guid.NewGuid(), Guid.NewGuid(), name, axaml, [photo], "v1");

        Assert.Equal(name, template.Name);
        Assert.Equal(axaml, template.Axaml);
        Assert.Same(photo, Assert.Single(template.Parameters));
        Assert.Equal("v1", template.Version);
    }

    [Fact]
    public void Restore_DuplicateParameterNames_RejectsTemplate()
    {
        Assert.Throws<ParameterInputException>(() => Restore([_guest, Image("Guest")]));
    }

    [Fact]
    public void Restore_SourceListCleared_PreservesParameters()
    {
        var parameters = new List<TemplateParameter> { _guest };
        var template = Restore(parameters);

        parameters.Clear();

        Assert.Same(_guest, Assert.Single(template.Parameters));
    }

    [Fact]
    public void ValidateAxaml_AtUtf16Limit_PreservesExactText()
    {
        var axaml = " " + string.Concat(Enumerable.Repeat("\U0001F642", 16_383)) + " ";

        Assert.Equal(axaml, Template.ValidateAxaml(axaml));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \t\r\n  ")]
    public void ValidateAxaml_BlankMarkup_RejectsEmptyTemplate(string? axaml)
    {
        var error = Assert.Throws<TemplateInputException>(() => Template.ValidateAxaml(axaml));

        Assert.Equal(TemplateInputError.EmptyTemplate, error.Error);
    }

    [Theory]
    [InlineData('a')]
    [InlineData(' ')]
    public void ValidateAxaml_AboveUtf16Limit_RejectsSizeFirst(char character)
    {
        var axaml = new string(character, 32_769);

        var error = Assert.Throws<TemplateInputException>(() => Template.ValidateAxaml(axaml));

        Assert.Equal(TemplateInputError.TemplateTooLarge, error.Error);
    }

    [Fact]
    public void AddParameter_NameUsedByOtherType_RejectsDuplicate()
    {
        Assert.Throws<ParameterExistsException>(() => _template.AddParameter(Image(" Guest ")));
    }

    [Fact]
    public void AddParameter_FourthImage_AllowsDifferentCase()
    {
        var template = Restore([_guest, _photo, Image("Logo"), Image("Banner")]);
        var candidate = Image("guest");

        template.AddParameter(candidate);

        Assert.Contains(candidate, template.Parameters);
    }

    [Fact]
    public void AddParameter_FourImages_RejectsOnlyAnotherImage()
    {
        var template = Restore([_photo, Image("Logo"), Image("Banner"), Image("Icon")]);

        template.AddParameter(Text("Title"));
        Assert.Throws<ParameterLimitException>(() => template.AddParameter(Image("Cover")));
    }

    [Theory]
    [InlineData("  Photo  ", "Photo")]
    [InlineData("guest", "guest")]
    public void UpdateParameter_AvailableOrOwnName_PreservesType(string name, string expected)
    {
        var updated = _template.UpdateParameter(_photo.Name, name, null);

        Assert.NotNull(updated);
        Assert.Equal(expected, updated.Name);
        Assert.Contains(updated, _template.Parameters);
        Assert.Equal(ParameterType.Image, updated.ParameterType);
        Assert.Equal(2, _template.Parameters.Count);
    }

    [Fact]
    public void UpdateParameter_NameUsedByOtherType_RejectsDuplicate()
    {
        Assert.Throws<ParameterExistsException>(() => _template.UpdateParameter(_photo.Name, " Guest ", null));
    }

    [Fact]
    public void UpdateParameter_UnknownName_ReturnsNull()
    {
        Assert.Null(_template.UpdateParameter("photo", "Cover", ParameterType.Image));
    }

    [Fact]
    public void UpdateParameter_Renamed_OnlyNewNameIdentifiesParameter()
    {
        Assert.NotNull(_template.UpdateParameter("Guest", "Speaker", null));

        Assert.Null(_template.UpdateParameter("Guest", "Guest", ParameterType.Image));
        Assert.False(_template.DeleteParameter("Guest"));
        Assert.True(_template.DeleteParameter("Speaker"));
        Assert.Same(_photo, Assert.Single(_template.Parameters));
    }

    [Fact]
    public void UpdateParameter_TextToFourthImage_PreservesName()
    {
        var template = Restore([_guest, _photo, Image("Logo"), Image("Banner")]);

        Assert.NotNull(template.UpdateParameter(_guest.Name, _guest.Name, ParameterType.Image));

        var updated = Assert.Single(template.Parameters, item => item.Name == _guest.Name);
        Assert.Equal(ParameterType.Image, updated.ParameterType);
    }

    [Fact]
    public void UpdateParameter_TextToFifthImage_RejectsChange()
    {
        var template = Restore([_guest, _photo, Image("Logo"), Image("Banner"), Image("Icon")]);

        Assert.Throws<ParameterLimitException>(() => template.UpdateParameter(_guest.Name, "Cover", ParameterType.Image));
    }

    [Fact]
    public void UpdateParameter_LegacyTemplateWithFiveImages_AllowsEdit()
    {
        var template = Restore(
            [_photo, Image("Logo"), Image("Banner"), Image("Icon"), Image("Cover")]);

        Assert.NotNull(template.UpdateParameter(_photo.Name, "Portrait", ParameterType.Image));

        Assert.Contains(template.Parameters, item => item.Name == "Portrait");
    }

    [Fact]
    public void UpdateParameter_LegacyTemplateWithFiveImages_AllowsConversionToText()
    {
        var template = Restore(
            [_photo, Image("Logo"), Image("Banner"), Image("Icon"), Image("Cover")]);

        Assert.NotNull(template.UpdateParameter(_photo.Name, _photo.Name, ParameterType.Text));

        var updated = Assert.Single(template.Parameters, item => item.Name == _photo.Name);
        Assert.Equal(ParameterType.Text, updated.ParameterType);
    }

    [Fact]
    public void BindParameters_LegacyTemplateWithFiveImages_RejectsGeneration()
    {
        var template = Restore(
            [_photo, Image("Logo"), Image("Banner"), Image("Icon"), Image("Cover")]);
        var values = template.Parameters.Select(item => new ParameterValue(item.Name, new byte[] { 1 })).ToArray();

        Assert.Throws<ParameterInputException>(() => template.BindParameters(values));
    }

    [Fact]
    public void BindParameters_MixedValuesInReverseOrder_UsesDeclaredNames()
    {
        byte[] bytes = [1, 2];

        var bindings = _template.BindParameters([new(_photo.Name, bytes), new(_guest.Name, "Sam & Jo")]);

        Assert.Single(bindings.Text);
        Assert.Equal("Sam & Jo", bindings.Text["Guest"]);
        Assert.Single(bindings.Images);
        Assert.Equal(bytes, bindings.Images["Photo"].ToArray());
    }

    [Fact]
    public void BindParameters_CaseDistinctNames_KeepSeparateValues()
    {
        var template = Restore([_guest, Text("guest")]);

        var bindings = template.BindParameters([new("guest", "Jo"), new("Guest", "Sam")]);

        Assert.Equal("Sam", bindings.Text["Guest"]);
        Assert.Equal("Jo", bindings.Text["guest"]);
    }

    [Fact]
    public void BindParameters_NoDefinitions_AcceptsNoValues()
    {
        var bindings = Restore([]).BindParameters([]);

        Assert.Empty(bindings.Text);
        Assert.Empty(bindings.Images);
    }

    [Fact]
    public void BindParameters_MissingValue_RejectsIncompleteSet()
    {
        Assert.Throws<ParameterInputException>(() => _template.BindParameters([new(_guest.Name, "Sam")]));
    }

    [Fact]
    public void BindParameters_DuplicateName_RejectsEvenWhenCountMatches()
    {
        Assert.Throws<ParameterInputException>(() =>
            _template.BindParameters([new(_guest.Name, "Sam"), new(_guest.Name, "Jo")]));
    }

    [Fact]
    public void BindParameters_UnknownName_RejectsEvenWhenCountMatches()
    {
        Assert.Throws<ParameterInputException>(() =>
            _template.BindParameters([new("guest", "Sam"), new(_photo.Name, new byte[] { 1 })]));
    }

    [Fact]
    public void BindParameters_TextForImage_RejectsWrongType()
    {
        Assert.Throws<ParameterInputException>(() =>
            _template.BindParameters([new(_guest.Name, "Sam"), new(_photo.Name, "Logo")]));
    }

    [Fact]
    public void BindParameters_ImageForText_RejectsWrongType()
    {
        var template = Restore([_guest]);

        Assert.Throws<ParameterInputException>(() => template.BindParameters([new(_guest.Name, new byte[] { 1 })]));
    }

    private static Template Restore(IEnumerable<TemplateParameter> parameters) =>
        Template.Restore(Guid.NewGuid(), Guid.NewGuid(), "Invitation", "<Grid />", parameters, "v1");

    private static TemplateParameter Text(string name) =>
        TemplateParameter.Create(name, ParameterType.Text);

    private static TemplateParameter Image(string name) =>
        TemplateParameter.Create(name, ParameterType.Image);
}
