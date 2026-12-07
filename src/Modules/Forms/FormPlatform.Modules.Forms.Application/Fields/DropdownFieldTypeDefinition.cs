using System.Text.Json;
using FormPlatform.Modules.Forms.Domain.Schema;
using FormPlatform.Modules.Forms.Contracts.Errors;

namespace FormPlatform.Modules.Forms.Application.Fields;

public sealed class DropdownFieldTypeDefinition : IFieldTypeDefinition
{
	private static readonly JsonElement Defaults = ParseElement("{\"required\":false,\"multiple\":false,\"options\":[]}");
	private static readonly IReadOnlyList<FieldConfigurationProperty> Properties =
	[
		new("required", "boolean", false, ParseElement("false")),
		new("multiple", "boolean", false, ParseElement("false")),
		new("options", "array", true, ParseElement("[]"))
	];

	public string Code
	{
		get
		{
			return "standard.select";
		}
	}

	public int ConfigVersion
	{
		get
		{
			return 1;
		}
	}

	public FieldDataType DataType
	{
		get
		{
			return FieldDataType.String;
		}
	}

	public IReadOnlyList<FieldConfigurationProperty> ConfigurationProperties
	{
		get
		{
			return Properties;
		}
	}

	public JsonElement DefaultConfiguration
	{
		get
		{
			return Defaults;
		}
	}

	public IReadOnlyList<FieldTypeConfigurationError> ValidateConfiguration(JsonElement configuration)
	{
		var errors = new List<FieldTypeConfigurationError>();

		if (configuration.ValueKind != JsonValueKind.Object)
		{
			return [ConfigurationError(FieldErrorCodes.ConfigInvalid, "", "Configuration must be an object.")];
		}

		ValidateAllowedProperties(configuration, ["required", "multiple", "options"], errors);
		ValidateBoolean(configuration, "required", errors);
		ValidateBoolean(configuration, "multiple", errors);

		if (configuration.TryGetProperty("options", out var options) == false)
		{
			errors.Add(
				ConfigurationError(
					FieldErrorCodes.ConfigTypeInvalid,
					"options", "At least one option is required."));

			return errors;
		}

		if (options.ValueKind != JsonValueKind.Array)
		{
			errors.Add(
				ConfigurationError(
					FieldErrorCodes.ConfigTypeInvalid,
					"options", "Options must be an array."));

			return errors;
		}

		if (options.GetArrayLength() == 0)
		{
			errors.Add(ConfigurationError(
				FieldErrorCodes.ConfigTypeInvalid,
				"options", "At least one option is required."));

			return errors;
		}

		var optionValues = new HashSet<string>(StringComparer.Ordinal);
		for (var optionIndex = 0; optionIndex < options.GetArrayLength(); optionIndex++)
		{
			var option = options[optionIndex];
			var optionPath = $"options[{optionIndex}]";

			if (option.ValueKind != JsonValueKind.Object)
			{
				errors.Add(ConfigurationError(
					FieldErrorCodes.ConfigTypeInvalid,
					optionPath,
					"Each option must be an object."));

				continue;
			}

			ValidateOptionProperties(option, optionPath, errors);

			var value = ReadRequiredString(option, "value", optionPath, errors);

			ReadRequiredString(option, "label", optionPath, errors);

			if (value is not null && optionValues.Add(value) == false)
			{
				errors.Add(ConfigurationError(
					FieldErrorCodes.ConfigOptionValueDuplicate,
					$"{optionPath}.value",
					"Option values must be unique."));
			}
		}

		return errors;
	}

	public IReadOnlyList<FieldTypeValueError> ValidateValue(
		bool isPresent, JsonElement value, JsonElement configuration)
	{
		var errors = new List<FieldTypeValueError>();
		var required = IsEnabled(configuration, "required");
		var multiple = IsEnabled(configuration, "multiple");

		if (isPresent == false || value.ValueKind == JsonValueKind.Null)
		{
			if (required == true)
			{
				errors.Add(new(SubmissionErrorCodes.FieldRequired, "A value is required."));
			}

			return errors;
		}

		var allowedValues =
			ReadOptionValues(configuration);

		if (multiple == true)
		{
			ValidateMultipleValue(value, required, allowedValues, errors);
			return errors;
		}

		ValidateSingleValue(value, required, allowedValues, errors);
		return errors;
	}

	private static void ValidateMultipleValue(
		JsonElement value,
		bool required,
		HashSet<string> allowedValues,
		List<FieldTypeValueError> errors)
	{
		if (value.ValueKind != JsonValueKind.Array)
		{
			errors.Add(new(SubmissionErrorCodes.FieldTypeInvalid, "The value must be an array of strings."));
			return;
		}

		if (value.GetArrayLength() == 0)
		{
			if (required == true)
			{
				errors.Add(
					new FieldTypeValueError(
						SubmissionErrorCodes.FieldRequired,
						"At least one value is required."));
			}

			return;
		}

		var selectedValues =
			new HashSet<string>(StringComparer.Ordinal);

		foreach (var selectedValue in value.EnumerateArray())
		{
			if (selectedValue.ValueKind != JsonValueKind.String)
			{
				errors.Add(
					new FieldTypeValueError(
						SubmissionErrorCodes.FieldTypeInvalid,
						"Every selected value must be a string."));
						
				continue;
			}

			var selected =
				selectedValue.GetString() ?? string.Empty;

			if (selectedValues.Add(selected) == false)
			{
				errors.Add(
					new FieldTypeValueError(
						SubmissionErrorCodes.FieldValueDuplicate,
						"Selected values must be unique."));

				continue;
			}

			if (allowedValues.Contains(selected) == false)
			{
				errors.Add(
					new FieldTypeValueError(
						SubmissionErrorCodes.FieldValueNotAllowed,
						"The selected value is not available for this field."));
			}
		}
	}

	private static void ValidateSingleValue(
		JsonElement value,
		bool required,
		HashSet<string> allowedValues,
		List<FieldTypeValueError> errors)
	{
		if (value.ValueKind != JsonValueKind.String)
		{
			errors.Add(
				new FieldTypeValueError(
					SubmissionErrorCodes.FieldTypeInvalid,
					"The value must be a string."));

			return;
		}

		var selected = value.GetString() ?? string.Empty;

		if (string.IsNullOrWhiteSpace(selected) == true)
		{
			if (required == true)
			{
				errors.Add(
					new FieldTypeValueError(
						SubmissionErrorCodes.FieldRequired,
						"A value is required."));
			}

			return;
		}

		if (allowedValues.Contains(selected) == false)
		{
			errors.Add(
				new FieldTypeValueError(
					SubmissionErrorCodes.FieldValueNotAllowed,
					"The selected value is not available for this field."));
		}
	}

	private static void ValidateAllowedProperties(
		JsonElement configuration,
		HashSet<string> allowed,
		List<FieldTypeConfigurationError> errors)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);

		foreach (var property in configuration.EnumerateObject())
		{
			if (seen.Add(property.Name) == false)
			{
				errors.Add(ConfigurationError(
					FieldErrorCodes.ConfigPropertyDuplicate,
					property.Name,
					"The configuration contains a duplicate property."));
			}

			if (allowed.Contains(property.Name) == false)
			{
				errors.Add(ConfigurationError(
					FieldErrorCodes.ConfigPropertyUnknown,
					property.Name,
					"The configuration property is not supported."));
			}
		}
	}

	private static void ValidateOptionProperties(
		JsonElement option,
		string optionPath,
		List<FieldTypeConfigurationError> errors)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (var property in option.EnumerateObject())
		{
			if (seen.Add(property.Name) == false)
			{
				errors.Add(ConfigurationError(
					FieldErrorCodes.ConfigPropertyDuplicate,
					$"{optionPath}.{property.Name}",
					"An option property is duplicated."));
			}

			if (property.Name != "value" && property.Name != "label")
			{
				errors.Add(ConfigurationError(
					FieldErrorCodes.ConfigPropertyUnknown,
					$"{optionPath}.{property.Name}",
					"Only value and label are supported for an option."));
			}
		}
	}

	private static string? ReadRequiredString(
		JsonElement option,
		string propertyName,
		string optionPath,
		List<FieldTypeConfigurationError> errors)
	{
		if (option.TryGetProperty(propertyName, out var propertyValue) == false ||
			propertyValue.ValueKind != JsonValueKind.String ||
			string.IsNullOrWhiteSpace(propertyValue.GetString()) == true)
		{
			errors.Add(ConfigurationError(
				FieldErrorCodes.ConfigTypeInvalid,
				$"{optionPath}.{propertyName}",
				$"Option {propertyName} must be a non-empty string."));

			return null;
		}

		return propertyValue.GetString();
	}

	private static HashSet<string> ReadOptionValues(JsonElement configuration)
	{
		var values =
			new HashSet<string>(StringComparer.Ordinal);

		if (configuration.TryGetProperty("options", out var options) == false
			|| options.ValueKind != JsonValueKind.Array)
		{
			return values;
		}

		foreach (var option in options.EnumerateArray())
		{
			if (option.ValueKind == JsonValueKind.Object &&
				option.TryGetProperty("value", out var optionValue) &&
				optionValue.ValueKind == JsonValueKind.String)
			{
				var optionText = optionValue.GetString();

				if (string.IsNullOrWhiteSpace(optionText) == false)
				{
					values.Add(optionText);
				}
			}
		}

		return values;
	}

	private static bool IsEnabled(JsonElement configuration, string propertyName)
	{
		return configuration.TryGetProperty(propertyName, out var propertyValue) &&
			propertyValue.ValueKind == JsonValueKind.True;
	}

	private static void ValidateBoolean(
		JsonElement configuration,
		string propertyName,
		List<FieldTypeConfigurationError> errors)
	{
		if (configuration.TryGetProperty(propertyName, out var propertyValue) &&
			propertyValue.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
		{
			errors.Add(
				ConfigurationError(
					FieldErrorCodes.ConfigTypeInvalid,
					propertyName,
					$"{propertyName} must be a boolean."));
		}
	}

	private static FieldTypeConfigurationError ConfigurationError(string code, string path, string message)
	{
		return new FieldTypeConfigurationError(code, path, message);
	}

	private static JsonElement ParseElement(string json)
	{
		using var document =
			JsonDocument.Parse(json);

		return document.RootElement.Clone();
	}
}
