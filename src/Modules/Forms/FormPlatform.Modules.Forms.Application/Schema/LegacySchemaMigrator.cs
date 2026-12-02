using FormPlatform.Modules.Forms.Contracts.Errors;
using System.Text.Json;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Domain.Schema;

namespace FormPlatform.Modules.Forms.Application.Schema;

public sealed record LegacySchemaMigrationResult(FormSchema? Schema, IReadOnlyList<SchemaValidationIssue> Errors)
{
    public bool IsValid
    {
        get
        {
            return Schema is not null && Errors.Count == 0;
        }
    }
}

/// <summary>Normalizes only the existing flat v1 schema. It never writes migrated content back to persistence.</summary>
public sealed class LegacySchemaMigrator
{
    private static readonly HashSet<string> RootProperties = ["schemaVersion", "metadata", "fields"];
    private static readonly HashSet<string> MetadataProperties = ["title", "description"];
    private static readonly HashSet<string> FieldProperties = ["id", "type", "name", "label", "config", "configuration", "configVersion"];

    public LegacySchemaMigrationResult Migrate(string json)
    {
        var errors = new List<SchemaValidationIssue>();
        if (string.IsNullOrWhiteSpace(json) || json.Length > SchemaDocument.MaximumDocumentLength)
        {
            return Invalid(LegacySchemaErrorCodes.SchemaInvalid, "$", "The legacy schema is empty or exceeds the allowed size.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = SchemaDocument.MaximumDepth });
        }
        catch (JsonException)
        {
            return Invalid(LegacySchemaErrorCodes.SchemaInvalid, "$", "The legacy schema is not valid JSON.");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Invalid(LegacySchemaErrorCodes.SchemaInvalid, "$", "The legacy schema root must be an object.");
            }

            CheckProperties(root, RootProperties, "$", errors);
            if (root.TryGetProperty("schemaVersion", out var version) &&
                (version.ValueKind != JsonValueKind.Number || version.TryGetInt32(out var number) == false || number != SchemaDocument.LegacySchemaVersion))
            {
                errors.Add(Issue(LegacySchemaErrorCodes.SchemaVersionUnsupported, "schemaVersion", "Only legacy schema version 1 can be migrated."));
            }

            FormSchemaMetadata metadata = new(null, null);
            if (root.TryGetProperty("metadata", out var metadataElement) == false || metadataElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Issue(LegacySchemaErrorCodes.SchemaMetadataInvalid, "metadata", "Legacy metadata must be an object."));
            }
            else
            {
                CheckProperties(metadataElement, MetadataProperties, "metadata", errors);
                metadata = new(ReadOptionalString(metadataElement, "title", "metadata.title", errors),
                    ReadOptionalString(metadataElement, "description", "metadata.description", errors));
            }

            var fields = new List<FormFieldDefinition>();
            if (root.TryGetProperty("fields", out var fieldsElement) == false || fieldsElement.ValueKind != JsonValueKind.Array)
            {
                errors.Add(Issue(LegacySchemaErrorCodes.SchemaFieldsInvalid, "fields", "Legacy fields must be an array."));
            }
            else
            {
                var index = 0;
                foreach (var field in fieldsElement.EnumerateArray())
                {
                    var path = $"fields[{index}]";
                    var migrated = MigrateField(field, path, errors);
                    if (migrated is not null)
                    {
                        fields.Add(migrated);
                    }
                    index++;
                }
            }

            if (errors.Count > 0)
            {
                return new(null, errors);
            }

            var schema = new FormSchema(
                SchemaDocument.CurrentSchemaVersion,
                metadata,
                [new FormPageDefinition("legacy-page", "General Information",
                    [new FormSectionDefinition("legacy-section", "Form Fields", fields)])]);
            return new(schema, []);
        }
    }

    private static FormFieldDefinition? MigrateField(JsonElement field, string path, List<SchemaValidationIssue> errors)
    {
        if (field.ValueKind != JsonValueKind.Object)
        {
            errors.Add(Issue(LegacySchemaErrorCodes.FieldInvalid, path, "Every legacy field must be an object."));
            return null;
        }

        CheckProperties(field, FieldProperties, path, errors);
        var id = ReadRequiredString(field, "id", $"{path}.id", errors);
        var oldType = ReadRequiredString(field, "type", $"{path}.type", errors);
        var name = ReadRequiredString(field, "name", $"{path}.name", errors);
        var label = field.TryGetProperty("label", out _)
            ? ReadRequiredString(field, "label", $"{path}.label", errors)
            : name;

        string? type = null;
        switch (oldType)
        {
            case "text":
            case "standard.text":
                type = "standard.text";
                break;
            case "number":
            case "standard.number":
                type = "standard.number";
                break;
        }
        if (type is null)
        {
            errors.Add(Issue(LegacySchemaErrorCodes.FieldTypeUnsupported, $"{path}.type", "This legacy field type cannot be migrated safely."));
        }

        var hasConfig = field.TryGetProperty("config", out var configuration);
        var hasConfiguration = field.TryGetProperty("configuration", out var legacyConfiguration);
        if (hasConfig && hasConfiguration)
        {
            errors.Add(Issue(LegacySchemaErrorCodes.FieldConfigAmbiguous, path, "A legacy field cannot define both config and configuration."));
        }
        else if (hasConfig == false && hasConfiguration)
        {
            configuration = legacyConfiguration;
        }

        if ((hasConfig == false && hasConfiguration == false) || configuration.ValueKind != JsonValueKind.Object)
        {
            errors.Add(Issue(LegacySchemaErrorCodes.FieldConfigInvalid, $"{path}.configuration", "Legacy field configuration must be an object."));
        }

        var configVersion = 1;
        if (field.TryGetProperty("configVersion", out var configVersionElement) &&
            (configVersionElement.ValueKind != JsonValueKind.Number || configVersionElement.TryGetInt32(out configVersion) == false || configVersion != 1))
        {
            errors.Add(Issue(LegacySchemaErrorCodes.FieldConfigVersionUnsupported, $"{path}.configVersion", "Only field configuration version 1 can be migrated."));
            configVersion = 1;
        }

        return type is null || string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(label) ||
               (hasConfig == false && hasConfiguration == false) || configuration.ValueKind != JsonValueKind.Object
            ? null
            : new FormFieldDefinition(id, type, name, label, configVersion, configuration.Clone());
    }

    private static string? ReadRequiredString(JsonElement parent, string property, string path, List<SchemaValidationIssue> errors)
    {
        if (parent.TryGetProperty(property, out var value) == false || value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
        {
            errors.Add(Issue(LegacySchemaErrorCodes.PropertyRequired, path, $"{property} must be a non-empty string."));
            return null;
        }

        return value.GetString();
    }

    private static string? ReadOptionalString(JsonElement parent, string property, string path, List<SchemaValidationIssue> errors)
    {
        if (parent.TryGetProperty(property, out var value) == false || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            errors.Add(Issue(LegacySchemaErrorCodes.MetadataInvalid, path, $"{property} must be a string or null."));
            return null;
        }

        return value.GetString();
    }

    private static void CheckProperties(JsonElement element, HashSet<string> allowed, string path, List<SchemaValidationIssue> errors)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (seen.Add(property.Name) == false)
            {
                errors.Add(Issue(LegacySchemaErrorCodes.PropertyDuplicate, path == "$" ? property.Name : $"{path}.{property.Name}", "The legacy schema contains a duplicate property."));
            }

            if (allowed.Contains(property.Name) == false)
            {
                errors.Add(Issue(LegacySchemaErrorCodes.PropertyUnsupported, path == "$" ? property.Name : $"{path}.{property.Name}",
                    "This legacy property cannot be preserved by the structured schema."));
            }
        }
    }

    private static LegacySchemaMigrationResult Invalid(string code, string path, string message)
    {
        return new LegacySchemaMigrationResult(null, [Issue(code, path, message)]);
    }

    private static SchemaValidationIssue Issue(string code, string path, string message)
    {
        return new SchemaValidationIssue(code, path, message);
    }
}
