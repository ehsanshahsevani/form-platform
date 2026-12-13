using FormPlatform.Modules.Forms.Contracts.Common;
using FormPlatform.Modules.Forms.Domain.Schema;
using System.Text.Json;

namespace FormPlatform.Modules.Forms.Application.Fields;

public sealed class TextFieldTypeDefinition : IFieldTypeDefinition
{
	private static readonly JsonElement Defaults = ParseElement("{\"required\":false}");
	private static readonly IReadOnlyList<FieldConfigurationProperty> Properties =
	[
		new("required", "boolean", false, ParseElement("false")),
		new("minLength", "integer", false),
		new("maxLength", "integer", false)
	];

	public string Code
	{
		get
		{
			return "standard.text";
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
			return [Error(FieldErrorCodes.ConfigInvalid, "", "Configuration must be an object.")];
		}

		ValidateAllowedProperties(configuration, ["required", "minLength", "maxLength"], errors);
		ValidateBoolean(configuration, "required", errors);

		var min = ReadInteger(configuration, "minLength", minimum: 0, errors);
		var max = ReadInteger(configuration, "maxLength", minimum: 1, errors);

		if (min is not null && max is not null && min > max)
		{
			errors.Add(Error(FieldErrorCodes.ConfigRangeInvalid, "", "minLength cannot exceed maxLength."));
		}

		return errors;
	}

	public IReadOnlyList<FieldTypeValueError> ValidateValue(
		bool isPresent,
		JsonElement value,
		JsonElement configuration)
	{
		var errors = new List<FieldTypeValueError>();
		var required =
			configuration.TryGetProperty("required", out var requiredValue) &&
			requiredValue.ValueKind == JsonValueKind.True;

		if (isPresent == false || value.ValueKind == JsonValueKind.Null)
		{
			if (required == true)
			{
				errors.Add(new(SubmissionErrorCodes.FieldRequired, "A value is required."));
			}

			return errors;
		}

		if (value.ValueKind != JsonValueKind.String)
		{
			errors.Add(new(SubmissionErrorCodes.FieldTypeInvalid, "The value must be a string."));
			return errors;
		}

		var text = value.GetString() ?? string.Empty;

		if (required == true && string.IsNullOrWhiteSpace(text))
		{
			errors.Add(new(SubmissionErrorCodes.FieldRequired, "A value is required."));
		}

		if (configuration.TryGetProperty("minLength", out var minLengthValue) &&
			minLengthValue.TryGetInt32(out var minLength) &&
			text.Length < minLength)
		{
			errors.Add(
				new FieldTypeValueError(
					SubmissionErrorCodes.FieldValueTooShort,
					$"The value must contain at least {minLength} characters."));
		}

		if (configuration.TryGetProperty("maxLength", out var maxLengthValue) &&
			maxLengthValue.TryGetInt32(out var maxLength) &&
			text.Length > maxLength)
		{
			errors.Add(
				new FieldTypeValueError(
					SubmissionErrorCodes.FieldValueTooLong,
					$"The value must contain no more than {maxLength} characters."));
		}

		return errors;
	}

	internal static FieldTypeConfigurationError Error(string code, string path, string message)
	{
		return new FieldTypeConfigurationError(code, path, message);
	}

	internal static JsonElement ParseElement(string json)
	{
		using var document = JsonDocument.Parse(json);
		return document.RootElement.Clone();
	}

	internal static void ValidateAllowedProperties(
		JsonElement configuration,
		HashSet<string> allowed,
		List<FieldTypeConfigurationError> errors)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);

		foreach (var property in configuration.EnumerateObject())
		{
			if (seen.Add(property.Name) == false)
			{
				errors.Add(
					Error(
						FieldErrorCodes.ConfigPropertyDuplicate,
						property.Name,
						"The configuration contains a duplicate property."));
			}

			if (allowed.Contains(property.Name) == false)
			{
				errors.Add(
					Error(
						FieldErrorCodes.ConfigPropertyUnknown,
						property.Name,
						"The configuration property is not supported."));
			}
		}
	}

	internal static void ValidateBoolean(
		JsonElement configuration,
		string property,
		List<FieldTypeConfigurationError> errors)
	{
		if (configuration.TryGetProperty(property, out var value) &&
			value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
		{
			errors.Add(
				Error(
					FieldErrorCodes.ConfigTypeInvalid,
					property,
					$"{property} must be a boolean."));
		}
	}

	internal static int? ReadInteger(
		JsonElement configuration,
		string property,
		int minimum,
		List<FieldTypeConfigurationError> errors)
	{
		if (configuration.TryGetProperty(property, out var value) == false)
		{
			return null;
		}

		if (value.ValueKind != JsonValueKind.Number ||
			value.TryGetInt32(out var parsed) == false ||
			parsed < minimum)
		{
			errors.Add(
				Error(
					FieldErrorCodes.ConfigTypeInvalid,
					property,
					$"{property} must be an integer greater than or equal to {minimum}."));

			return null;
		}

		return parsed;
	}
}
