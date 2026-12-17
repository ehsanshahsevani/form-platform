using FormPlatform.Modules.Forms.Domain.Schema;
using System.Text.Json;

namespace FormPlatform.Modules.Forms.Application.Fields;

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
