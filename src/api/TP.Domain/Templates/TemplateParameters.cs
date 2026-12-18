namespace TP.Domain.Templates;

public sealed class TemplateParameters(IEnumerable<TemplateParameter> parameters)
{
    public const int MaxImages = 4;

    public IReadOnlyList<TemplateParameter> Items { get; } = parameters.ToList().AsReadOnly();
    private int ImageCount => Items.Count(item => item.ParameterType == ParameterType.Image);

    public void ValidateAddition(TemplateParameter parameter)
    {
        RequireAvailableName(parameter.Name);
        if (parameter.ParameterType == ParameterType.Image && ImageCount >= MaxImages)
        {
            throw new ParameterLimitException();
        }
    }

    public TemplateParameter? Rename(Guid id, string? newName)
    {
        var current = Items.FirstOrDefault(parameter => parameter.Id == id);
        if (current is null)
        {
            return null;
        }

        var renamed = TemplateParameter.Create(id, newName, current.ParameterType);
        RequireAvailableName(renamed.Name, id);
        return renamed;
    }

    private void RequireAvailableName(string name, Guid? exceptId = null)
    {
        if (Items.Any(item => item.Id != exceptId && item.Name == name))
        {
            throw new ParameterExistsException();
        }
    }

    public TemplateBindings Bind(IReadOnlyList<ParameterValue> values)
    {
        if (values.Count != Items.Count || ImageCount > MaxImages)
        {
            throw new ParameterInputException();
        }

        var remaining = Items.ToDictionary(item => item.Id);
        var bindings = new TemplateBindings();
        foreach (var value in values)
        {
            if (!remaining.Remove(value.ParameterId, out var parameter))
            {
                throw new ParameterInputException();
            }

            bindings.Add(parameter, value);
        }

        return bindings;
    }
}
