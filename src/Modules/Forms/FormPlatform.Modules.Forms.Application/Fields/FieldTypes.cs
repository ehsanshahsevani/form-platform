using FormPlatform.Application.Abstractions;
using FormPlatform.Modules.Forms.Domain.Schema;
using System.Text.Json;

namespace FormPlatform.Modules.Forms.Application.Fields;

public sealed record FieldConfigurationProperty(
	string Name,
	string DataType,
	bool Required,
	JsonElement? DefaultValue = null);

public sealed record FieldTypeConfigurationError(string Code, string Path, string Message);

public interface IFieldTypeDefinition
{
	string Code { get; }
	int ConfigVersion { get; }
	FieldDataType DataType { get; }
	IReadOnlyList<FieldConfigurationProperty> ConfigurationProperties { get; }
	JsonElement DefaultConfiguration { get; }
	IReadOnlyList<FieldTypeConfigurationError> ValidateConfiguration(JsonElement configuration);
	IReadOnlyList<FieldTypeValueError> ValidateValue(bool isPresent, JsonElement value, JsonElement configuration);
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
				throw new ArgumentException(
					"Field type codes and configuration versions must be valid.",
					nameof(definitions));
			}

			if (map.TryAdd(definition.Code, definition) == false)
			{
				throw new ArgumentException(
					$"Field type '{definition.Code}' is registered more than once.",
					nameof(definitions));
			}
		}

		_definitions = map;
	}

	public bool TryGet(string fieldType, out IFieldTypeDefinition? definition)
	{
		return _definitions.TryGetValue(fieldType, out definition);
	}

	public IReadOnlyCollection<IFieldTypeDefinition> GetAll()
	{
		return _definitions.Values
			.OrderBy(item => item.Code, StringComparer.Ordinal)
			.ToArray();
	}
}
