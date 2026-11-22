using System.Globalization;
using System.Text.Json;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Domain.Schema;

namespace FormPlatform.Modules.Forms.Application.Fields;

public sealed record FieldConfigurationProperty(string Name, string DataType, bool Required, JsonElement? DefaultValue = null);

public sealed record FieldTypeConfigurationError(string Code, string Path, string Message);

public interface IFieldTypeDefinition
{
    string Code { get; }
    int ConfigVersion { get; }
    FieldDataType DataType { get; }
    IReadOnlyList<FieldConfigurationProperty> ConfigurationProperties { get; }
    JsonElement DefaultConfiguration { get; }
    IReadOnlyList<FieldTypeConfigurationError> ValidateConfiguration(JsonElement configuration);
}

public interface IFieldTypeRegistry
{
    bool TryGet(string fieldType, out IFieldTypeDefinition? definition);
    IReadOnlyCollection<IFieldTypeDefinition> GetAll();
}

public sealed class FieldTypeRegistry : IFieldTypeRegistry
{
    private readonly IReadOnlyDictionary<string, IFieldTypeDefinition> _definitions;

    public FieldTypeRegistry(IEnumerable<IFieldTypeDefinition> definitions)
    {
        var map = new Dictionary<string, IFieldTypeDefinition>(StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            if (string.IsNullOrWhiteSpace(definition.Code) || definition.ConfigVersion <= 0)
            {
                throw new ArgumentException("Field type codes and configuration versions must be valid.", nameof(definitions));
            }

            if (!map.TryAdd(definition.Code, definition))
            {
                throw new ArgumentException($"Field type '{definition.Code}' is registered more than once.", nameof(definitions));
            }
        }

        _definitions = map;
    }

    public bool TryGet(string fieldType, out IFieldTypeDefinition? definition) => _definitions.TryGetValue(fieldType, out definition);

    public IReadOnlyCollection<IFieldTypeDefinition> GetAll() => _definitions.Values.OrderBy(item => item.Code, StringComparer.Ordinal).ToArray();
}

public sealed class TextFieldTypeDefinition : IFieldTypeDefinition
{
    private static readonly JsonElement Defaults = ParseElement("{\"required\":false}");
    private static readonly IReadOnlyList<FieldConfigurationProperty> Properties =
    [
        new("required", "boolean", false, ParseElement("false")),
        new("minLength", "integer", false),
        new("maxLength", "integer", false)
    ];

    public string Code => "standard.text";
    public int ConfigVersion => 1;
    public FieldDataType DataType => FieldDataType.String;
    public IReadOnlyList<FieldConfigurationProperty> ConfigurationProperties => Properties;
    public JsonElement DefaultConfiguration => Defaults;

    public IReadOnlyList<FieldTypeConfigurationError> ValidateConfiguration(JsonElement configuration)
    {
        var errors = new List<FieldTypeConfigurationError>();
        if (configuration.ValueKind != JsonValueKind.Object)
        {
            return [Error("field.config.invalid", "", "Configuration must be an object.")];
        }

        ValidateAllowedProperties(configuration, ["required", "minLength", "maxLength"], errors);
        ValidateBoolean(configuration, "required", errors);
        var min = ReadInteger(configuration, "minLength", minimum: 0, errors);
        var max = ReadInteger(configuration, "maxLength", minimum: 1, errors);
        if (min is not null && max is not null && min > max)
        {
            errors.Add(Error("field.config.range.invalid", "", "minLength cannot exceed maxLength."));
        }

        return errors;
    }

    internal static FieldTypeConfigurationError Error(string code, string path, string message) => new(code, path, message);

    internal static JsonElement ParseElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    internal static void ValidateAllowedProperties(JsonElement configuration, HashSet<string> allowed, List<FieldTypeConfigurationError> errors)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in configuration.EnumerateObject())
        {
            if (!seen.Add(property.Name))
            {
                errors.Add(Error("field.config.property.duplicate", property.Name, "The configuration contains a duplicate property."));
            }

            if (!allowed.Contains(property.Name))
            {
                errors.Add(Error("field.config.property.unknown", property.Name, "The configuration property is not supported."));
            }
        }
    }

    internal static void ValidateBoolean(JsonElement configuration, string property, List<FieldTypeConfigurationError> errors)
    {
        if (configuration.TryGetProperty(property, out var value) && value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            errors.Add(Error("field.config.type.invalid", property, $"{property} must be a boolean."));
        }
    }

    internal static int? ReadInteger(JsonElement configuration, string property, int minimum, List<FieldTypeConfigurationError> errors)
    {
        if (!configuration.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var parsed) || parsed < minimum)
        {
            errors.Add(Error("field.config.type.invalid", property, $"{property} must be an integer greater than or equal to {minimum}."));
            return null;
        }

        return parsed;
    }
}

public sealed class NumberFieldTypeDefinition : IFieldTypeDefinition
{
    private static readonly JsonElement Defaults = TextFieldTypeDefinition.ParseElement("{\"required\":false,\"integerOnly\":false}");
    private static readonly IReadOnlyList<FieldConfigurationProperty> Properties =
    [
        new("required", "boolean", false, TextFieldTypeDefinition.ParseElement("false")),
        new("min", "number", false),
        new("max", "number", false),
        new("integerOnly", "boolean", false, TextFieldTypeDefinition.ParseElement("false"))
    ];

    public string Code => "standard.number";
    public int ConfigVersion => 1;
    public FieldDataType DataType => FieldDataType.Number;
    public IReadOnlyList<FieldConfigurationProperty> ConfigurationProperties => Properties;
    public JsonElement DefaultConfiguration => Defaults;

    public IReadOnlyList<FieldTypeConfigurationError> ValidateConfiguration(JsonElement configuration)
    {
        var errors = new List<FieldTypeConfigurationError>();
        if (configuration.ValueKind != JsonValueKind.Object)
        {
            return [TextFieldTypeDefinition.Error("field.config.invalid", "", "Configuration must be an object.")];
        }

        TextFieldTypeDefinition.ValidateAllowedProperties(configuration, ["required", "min", "max", "integerOnly"], errors);
        TextFieldTypeDefinition.ValidateBoolean(configuration, "required", errors);
        TextFieldTypeDefinition.ValidateBoolean(configuration, "integerOnly", errors);
        var min = ReadDecimal(configuration, "min", errors);
        var max = ReadDecimal(configuration, "max", errors);
        if (min is not null && max is not null && min > max)
        {
            errors.Add(TextFieldTypeDefinition.Error("field.config.range.invalid", "", "min cannot exceed max."));
        }

        if (min is not null && max is not null &&
            configuration.TryGetProperty("integerOnly", out var integerOnly) && integerOnly.ValueKind == JsonValueKind.True &&
            decimal.Ceiling(min.Value) > decimal.Floor(max.Value))
        {
            errors.Add(TextFieldTypeDefinition.Error("field.config.range.empty", "", "No integer value is possible between min and max."));
        }

        return errors;
    }

    private static decimal? ReadDecimal(JsonElement configuration, string property, List<FieldTypeConfigurationError> errors)
    {
        if (!configuration.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Number || !decimal.TryParse(value.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            errors.Add(TextFieldTypeDefinition.Error("field.config.type.invalid", property, $"{property} must be a JSON number within the supported decimal range."));
            return null;
        }

        return parsed;
    }
}
