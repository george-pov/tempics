using TP.Domain.Templates;
using Xunit;

namespace TP.Domain.Test.Templates;

public sealed class TemplateParametersTests
{
    private readonly TemplateParameter _guest = Text("Guest");
    private readonly TemplateParameter _photo = Image("Photo");
    private readonly TemplateParameters _parameters;

    public TemplateParametersTests()
    {
        _parameters = new TemplateParameters([_guest, _photo]);
    }

    [Fact]
    public void ValidateAddition_NameUsedByOtherType_RejectsDuplicate()
    {
        Assert.Throws<ParameterExistsException>(() => _parameters.ValidateAddition(Image(" Guest ")));
    }

    [Fact]
    public void ValidateAddition_FourthImage_AllowsDifferentCase()
    {
        var parameters = new TemplateParameters([_guest, _photo, Image("Logo"), Image("Banner")]);
        var candidate = Image("guest");

        parameters.ValidateAddition(candidate);

        Assert.DoesNotContain(candidate, parameters.Items);
    }

    [Fact]
    public void ValidateAddition_FourImages_RejectsOnlyAnotherImage()
    {
        var parameters = new TemplateParameters([_photo, Image("Logo"), Image("Banner"), Image("Icon")]);

        parameters.ValidateAddition(Text("Title"));
        Assert.Throws<ParameterLimitException>(() => parameters.ValidateAddition(Image("Cover")));
    }

    [Theory]
    [InlineData("  Photo  ", "Photo")]
    [InlineData("guest", "guest")]
    public void Rename_AvailableOrOwnName_PreservesIdentityAndType(string name, string expected)
    {
        var renamed = _parameters.Rename(_photo.Id, name);

        Assert.NotNull(renamed);
        Assert.Equal(_photo.Id, renamed.Id);
        Assert.Equal(ParameterType.Image, renamed.ParameterType);
        Assert.Equal(expected, renamed.Name);
    }

    [Fact]
    public void Rename_NameUsedByOtherType_RejectsDuplicate()
    {
        Assert.Throws<ParameterExistsException>(() => _parameters.Rename(_photo.Id, " Guest "));
    }

    [Fact]
    public void Rename_UnknownId_ReturnsNull()
    {
        Assert.Null(_parameters.Rename(Guid.NewGuid(), "Cover"));
    }

    [Fact]
    public void Rename_LegacyTemplateWithFiveImages_AllowsEdit()
    {
        var parameters = new TemplateParameters(
            [_photo, Image("Logo"), Image("Banner"), Image("Icon"), Image("Cover")]);

        var renamed = parameters.Rename(_photo.Id, "Portrait");

        Assert.Equal("Portrait", renamed?.Name);
    }

    [Fact]
    public void Bind_LegacyTemplateWithFiveImages_RejectsGeneration()
    {
        var parameters = new TemplateParameters(
            [_photo, Image("Logo"), Image("Banner"), Image("Icon"), Image("Cover")]);
        var values = parameters.Items.Select(item => new ParameterValue(item.Id, new byte[] { 1 })).ToArray();

        Assert.Throws<ParameterInputException>(() => parameters.Bind(values));
    }

    [Fact]
    public void Bind_MixedValuesInReverseOrder_UsesDeclaredNames()
    {
        byte[] bytes = [1, 2];

        var bindings = _parameters.Bind([new(_photo.Id, bytes), new(_guest.Id, "Sam & Jo")]);

        Assert.Single(bindings.Text);
        Assert.Equal("Sam & Jo", bindings.Text["Guest"]);
        Assert.Single(bindings.Images);
        Assert.Equal(bytes, bindings.Images["Photo"].ToArray());
    }

    [Fact]
    public void Bind_NoDefinitions_AcceptsNoValues()
    {
        var bindings = new TemplateParameters([]).Bind([]);

        Assert.Empty(bindings.Text);
        Assert.Empty(bindings.Images);
    }

    [Fact]
    public void Bind_MissingValue_RejectsIncompleteSet()
    {
        Assert.Throws<ParameterInputException>(() => _parameters.Bind([new(_guest.Id, "Sam")]));
    }

    [Fact]
    public void Bind_DuplicateId_RejectsEvenWhenCountMatches()
    {
        Assert.Throws<ParameterInputException>(() =>
            _parameters.Bind([new(_guest.Id, "Sam"), new(_guest.Id, "Jo")]));
    }

    [Fact]
    public void Bind_UnknownId_RejectsEvenWhenCountMatches()
    {
        Assert.Throws<ParameterInputException>(() =>
            _parameters.Bind([new(Guid.NewGuid(), "Sam"), new(_photo.Id, new byte[] { 1 })]));
    }

    [Fact]
    public void Bind_TextForImage_RejectsWrongType()
    {
        Assert.Throws<ParameterInputException>(() =>
            _parameters.Bind([new(_guest.Id, "Sam"), new(_photo.Id, "Logo")]));
    }

    [Fact]
    public void Bind_ImageForText_RejectsWrongType()
    {
        var parameters = new TemplateParameters([_guest]);

        Assert.Throws<ParameterInputException>(() => parameters.Bind([new(_guest.Id, new byte[] { 1 })]));
    }

    private static TemplateParameter Text(string name) =>
        TemplateParameter.Create(Guid.NewGuid(), name, ParameterType.Text);

    private static TemplateParameter Image(string name) =>
        TemplateParameter.Create(Guid.NewGuid(), name, ParameterType.Image);
}
