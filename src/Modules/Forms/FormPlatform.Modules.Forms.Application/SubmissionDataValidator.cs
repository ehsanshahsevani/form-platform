using System.Text.Json;
using FormPlatform.Application.Abstractions;
using FormPlatform.Modules.Forms.Application.Fields;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Domain.Schema;
using FormPlatform.Modules.Forms.Contracts.Errors;

namespace FormPlatform.Modules.Forms.Application;

public sealed class SubmissionDataValidator(IFieldTypeRegistry fieldTypes)
{
	public IReadOnlyList<ErrorDetail> Validate(FormSchema schema, string? dataJson)
	{
		if (string.IsNullOrWhiteSpace(dataJson) || dataJson.Length > SchemaDocument.MaximumDocumentLength)
		{
			return [new(SubmissionErrorCodes.InvalidData, "data", "Submission data is required and must not exceed the allowed size.")];
		}

		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(dataJson, new JsonDocumentOptions { MaxDepth = SchemaDocument.MaximumDepth });
		}
		catch (JsonException)
		{
			return [new(SubmissionErrorCodes.InvalidData, "data", "Submission data must be valid JSON.")];
		}

		using (document)
		{
			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object)
			{
				return [new(SubmissionErrorCodes.DataObjectRequired, "data", "Submission data must be a JSON object.")];
			}

			return ValidateProperties(schema, root);
		}
	}

	private IReadOnlyList<ErrorDetail> ValidateProperties(FormSchema schema, JsonElement data)
	{
		var errors = new List<ErrorDetail>();
		var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
		foreach (var property in data.EnumerateObject())
		{
			if (values.TryAdd(property.Name, property.Value) == false)
			{
				errors.Add(new(SubmissionErrorCodes.DataPropertyDuplicate, $"data.{property.Name}", "Submission data contains a duplicate field."));
			}
		}

		var fields = schema.Pages
			.SelectMany(page => page.Sections)
			.SelectMany(section => section.Fields)
			.ToDictionary(field => field.Name, StringComparer.Ordinal);

		foreach (var property in values.Keys)
		{
			if (fields.ContainsKey(property) == false)
			{
				errors.Add(new(SubmissionErrorCodes.DataPropertyUnknown, $"data.{property}", "The submitted field is not defined in this form version."));
			}
		}

		foreach (var field in fields.Values)
		{
			var isPresent = values.TryGetValue(field.Name, out var value);
			if (fieldTypes.TryGet(field.Type, out var definition) == false || definition is null)
			{
				errors.Add(new(SubmissionErrorCodes.PublishedSchemaInvalid, $"schema.fields.{field.Name}", "The published form uses an unavailable field type."));
				continue;
			}

			var valueErrors = definition.ValidateValue(isPresent, value, field.Configuration);
			foreach (var valueError in valueErrors)
			{
				errors.Add(new(valueError.Code, $"data.{field.Name}", valueError.Message));
			}
		}

		return errors;
	}
}
