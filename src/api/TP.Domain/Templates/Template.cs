namespace TP.Domain.Templates;

public sealed class Template
{
    public const int MaxAxamlLength = 32_768;
    public const int MaxImageParameters = 4;

    private readonly List<TemplateParameter> _parameters;

    private Template(
        Guid userId, Guid id, string name, string axaml, IEnumerable<TemplateParameter> parameters, string? version)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);

        UserId = userId;
        Id = id;
        Name = name;
        Axaml = axaml;
        _parameters = parameters.ToList();
        Parameters = _parameters.AsReadOnly();
        Version = version;
    }

    public Guid UserId { get; }
    public Guid Id { get; }
    public string Name { get; private set; }
    public string Axaml { get; private set; }
    public IReadOnlyList<TemplateParameter> Parameters { get; }
    public string? Version { get; }

    private int ImageParameterCount => _parameters.Count(item => item.ParameterType == ParameterType.Image);

    public static Template Create(Guid userId, Guid id, string? name, string? axaml)
    {
        return new Template(userId, id, ValidateName(name), ValidateAxaml(axaml), [], null);
    }

    // Stored templates may predate the current write rules.
    public static Template Restore(
        Guid userId, Guid id, string name, string axaml, IEnumerable<TemplateParameter> parameters, string version)
    {
        var template = new Template(userId, id, name, axaml, parameters, version);
        var names = new HashSet<string>();
        if (template.Parameters.Any(parameter => !names.Add(parameter.Name)))
        {
            throw new ParameterInputException();
        }

        return template;
    }

    public void Update(string? name, string? axaml)
    {
        (Name, Axaml) = (ValidateName(name), ValidateAxaml(axaml));
    }

    private static string ValidateName(string? name)
    {
        if (!NameValidator.TryParse(name, out var normalizedName, allowSpaces: true))
        {
            throw new TemplateInputException(normalizedName.Length switch
            {
                0 => TemplateInputError.EmptyName,
                > NameValidator.MaxLength => TemplateInputError.NameTooLong,
                _ => TemplateInputError.InvalidNameCharacters
            });
        }

        return normalizedName;
    }

    public static string ValidateAxaml(string? axaml)
    {
        if (axaml?.Length > MaxAxamlLength)
        {
            throw new TemplateInputException(TemplateInputError.TemplateTooLarge);
        }

        if (string.IsNullOrWhiteSpace(axaml))
        {
            throw new TemplateInputException(TemplateInputError.EmptyTemplate);
        }

        return axaml;
    }

    public void AddParameter(TemplateParameter parameter)
    {
        ValidateParameterChange(parameter, null);
        _parameters.Add(parameter);
    }

    public TemplateParameter? UpdateParameter(string originalName, string? name, ParameterType? parameterType)
    {
        var index = _parameters.FindIndex(parameter => parameter.Name == originalName);
        if (index < 0)
        {
            return null;
        }

        var current = _parameters[index];
        var updated = TemplateParameter.Create(name, parameterType ?? current.ParameterType);
        ValidateParameterChange(updated, current);
        _parameters[index] = updated;
        return updated;
    }

    public bool DeleteParameter(string name) => _parameters.RemoveAll(parameter => parameter.Name == name) > 0;

    private void ValidateParameterChange(TemplateParameter parameter, TemplateParameter? current)
    {
        if (parameter.Name != current?.Name && Parameters.Any(item => item.Name == parameter.Name))
        {
            throw new ParameterExistsException();
        }

        if (parameter.ParameterType == ParameterType.Image &&
            current?.ParameterType != ParameterType.Image && ImageParameterCount >= MaxImageParameters)
        {
            throw new ParameterLimitException();
        }
    }

    public TemplateBindings BindParameters(IReadOnlyList<ParameterValue> values)
    {
        if (values.Count != Parameters.Count || ImageParameterCount > MaxImageParameters)
        {
            throw new ParameterInputException();
        }

        var remaining = Parameters.ToDictionary(item => item.Name);
        var bindings = new TemplateBindings();
        foreach (var value in values)
        {
            if (!remaining.Remove(value.Name, out var parameter))
            {
                throw new ParameterInputException();
            }

            bindings.Add(parameter, value);
        }

        return bindings;
    }
}
