using FormPlatform.Modules.Forms.Contracts.Common;
using FormPlatform.Modules.Forms.Domain.Schema;
using System.Globalization;
using System.Text.Json;

namespace FormPlatform.Modules.Forms.Application.Fields;

public sealed class NumberFieldTypeDefinition : IFieldTypeDefinition
{
	private static readonly JsonElement Defaults =
		TextFieldTypeDefinition.ParseElement("{\"required\":false,\"integerOnly\":false}");
	private static readonly IReadOnlyList<FieldConfigurationProperty> Properties =
	[
		new("required", "boolean", false, TextFieldTypeDefinition.ParseElement("false")),
		new("min", "number", false),
		new("max", "number", false),
		new("integerOnly", "boolean", false, TextFieldTypeDefinition.ParseElement("false"))
	];

	public string Code
	{
		get
		{
			return "standard.number";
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
			return FieldDataType.Number;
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
			return [TextFieldTypeDefinition.Error(FieldErrorCodes.ConfigInvalid, "", "Configuration must be an object.")];
		}

		TextFieldTypeDefinition.ValidateAllowedProperties(configuration, ["required", "min", "max", "integerOnly"], errors);
		TextFieldTypeDefinition.ValidateBoolean(configuration, "required", errors);
		TextFieldTypeDefinition.ValidateBoolean(configuration, "integerOnly", errors);

		var min = ReadDecimal(configuration, "min", errors);
		var max = ReadDecimal(configuration, "max", errors);

		if (min is not null && max is not null && min > max)
		{
			errors.Add(TextFieldTypeDefinition.Error(FieldErrorCodes.ConfigRangeInvalid, "", "min cannot exceed max."));
		}

		if (min is not null && max is not null &&
			configuration.TryGetProperty("integerOnly", out var integerOnly) &&
			integerOnly.ValueKind == JsonValueKind.True &&
			decimal.Ceiling(min.Value) > decimal.Floor(max.Value))
		{
			errors.Add(
				TextFieldTypeDefinition.Error(
					FieldErrorCodes.ConfigRangeEmpty,
					"",
					"No integer value is possible between min and max."));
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

		if (value.ValueKind != JsonValueKind.Number ||
			decimal.TryParse(
				value.GetRawText(),
				NumberStyles.Float,
				CultureInfo.InvariantCulture,
				out var number) == false)
		{
			errors.Add(new(SubmissionErrorCodes.FieldTypeInvalid, "The value must be a supported JSON number."));
			return errors;
		}

		if (configuration.TryGetProperty("min", out var minValue) &&
			decimal.TryParse(minValue.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture, out var min) &&
			number < min)
		{
			errors.Add(new(SubmissionErrorCodes.FieldValueOutOfRange, "The value is below the configured minimum."));
		}

		if (configuration.TryGetProperty("max", out var maxValue) &&
			decimal.TryParse(maxValue.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture, out var max) &&
			number > max)
		{
			errors.Add(new(SubmissionErrorCodes.FieldValueOutOfRange, "The value is above the configured maximum."));
		}

		if (configuration.TryGetProperty("integerOnly", out var integerOnlyValue) &&
			integerOnlyValue.ValueKind == JsonValueKind.True &&
			decimal.Truncate(number) != number)
		{
			errors.Add(new(SubmissionErrorCodes.FieldIntegerRequired, "The value must be an integer."));
		}

		return errors;
	}

	private static decimal? ReadDecimal(
		JsonElement configuration,
		string property,
		List<FieldTypeConfigurationError> errors)
	{
		if (configuration.TryGetProperty(property, out var value) == false)
		{
			return null;
		}

		if (value.ValueKind != JsonValueKind.Number ||
			decimal.TryParse(
				value.GetRawText(),
				NumberStyles.Float,
				CultureInfo.InvariantCulture,
				out var parsed) == false)
		{
			errors.Add(
				TextFieldTypeDefinition.Error(
					FieldErrorCodes.ConfigTypeInvalid,
					property,
					$"{property} must be a JSON number within the supported decimal range."));

			return null;
		}

		return parsed;
	}
}
