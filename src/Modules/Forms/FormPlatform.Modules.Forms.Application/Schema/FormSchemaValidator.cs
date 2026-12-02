using FormPlatform.Modules.Forms.Contracts.Errors;
using System.Text.Json;
using FormPlatform.Modules.Forms.Application.Fields;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Domain.Schema;

namespace FormPlatform.Modules.Forms.Application.Schema;

public interface IFormSchemaValidator
{
    SchemaValidationResult ValidateDraft(string? json);
    SchemaValidationResult ValidateForPublish(string? json);
}

public sealed class FormSchemaValidator(
    IFieldTypeRegistry registry,
    FormSchemaSerializer serializer,
    LegacySchemaMigrator legacyMigrator) : IFormSchemaValidator
{
    public SchemaValidationResult ValidateDraft(string? json)
    {
        return Validate(json, requireFields: false);
    }

    public SchemaValidationResult ValidateForPublish(string? json)
    {
        return Validate(json, requireFields: true);
    }

    private SchemaValidationResult Validate(string? json, bool requireFields)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > SchemaDocument.MaximumDocumentLength)
        {
            return new(null, [new(SchemaErrorCodes.SizeInvalid, "$", "The schema is empty or exceeds the allowed size.")]);
        }

        if (SchemaDocument.TryGetVersion(json, out var version) == false)
        {
            try
            {
                using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = SchemaDocument.MaximumDepth });
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return new(null, [new(SchemaErrorCodes.RootInvalid, "$", "The schema root must be an object.")]);
                }
            }
            catch (JsonException)
            {
                return new(null, [new(SchemaErrorCodes.JsonInvalid, "$", "The schema document is not valid JSON.")]);
            }

            return new(null, [new(SchemaErrorCodes.VersionUnsupported, "schemaVersion", "The schema version is invalid or unsupported.")]);
        }

        FormSchema? schema;
        IReadOnlyList<SchemaValidationIssue> structuralErrors;
        if (version == SchemaDocument.LegacySchemaVersion)
        {
            var migrated = legacyMigrator.Migrate(json);
            schema = migrated.Schema;
            structuralErrors = migrated.Errors;
        }
        else
        {
            var parsed = serializer.Deserialize(json);
            schema = parsed.Schema;
            structuralErrors = parsed.Errors;
        }

        if (schema is null || structuralErrors.Count > 0)
        {
            return new(null, structuralErrors);
        }

        var errors = new List<SchemaValidationIssue>();
        var pageIds = new HashSet<string>(StringComparer.Ordinal);
        var sectionIds = new HashSet<string>(StringComparer.Ordinal);
        var fieldIds = new HashSet<string>(StringComparer.Ordinal);
        var fieldNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fieldCount = 0;

        for (var pageIndex = 0; pageIndex < schema.Pages.Count; pageIndex++)
        {
            var page = schema.Pages[pageIndex];
            if (pageIds.Add(page.Id) == false)
            {
                errors.Add(new(SchemaErrorCodes.PageIdDuplicate, $"pages[{pageIndex}].id", "Page IDs must be unique within a schema."));
            }

            for (var sectionIndex = 0; sectionIndex < page.Sections.Count; sectionIndex++)
            {
                var section = page.Sections[sectionIndex];
                var sectionPath = $"pages[{pageIndex}].sections[{sectionIndex}]";
                if (sectionIds.Add(section.Id) == false)
                {
                    errors.Add(new(SchemaErrorCodes.SectionIdDuplicate, $"{sectionPath}.id", "Section IDs must be unique within a schema."));
                }

                for (var fieldIndex = 0; fieldIndex < section.Fields.Count; fieldIndex++)
                {
                    fieldCount++;
                    var field = section.Fields[fieldIndex];
                    var fieldPath = $"{sectionPath}.fields[{fieldIndex}]";
                    if (fieldIds.Add(field.Id) == false)
                    {
                        errors.Add(new(FieldErrorCodes.IdDuplicate, $"{fieldPath}.id", "Field IDs must be unique within a schema."));
                    }

                    if (fieldNames.Add(field.Name) == false)
                    {
                        errors.Add(new(FieldErrorCodes.NameDuplicate, $"{fieldPath}.name", "Field names must be unique within a schema."));
                    }

                    if (registry.TryGet(field.Type, out var definition) == false || definition is null)
                    {
                        errors.Add(new(FieldErrorCodes.TypeUnknown, $"{fieldPath}.type", "The field type is not supported."));
                        continue;
                    }

                    if (field.ConfigVersion != definition.ConfigVersion)
                    {
                        errors.Add(new(FieldErrorCodes.ConfigVersionUnsupported, $"{fieldPath}.configVersion", "The field configuration version is not supported."));
                        continue;
                    }

                    foreach (var error in definition.ValidateConfiguration(field.Configuration))
                    {
                        var configPath = string.IsNullOrEmpty(error.Path)
                            ? $"{fieldPath}.config"
                            : $"{fieldPath}.config.{error.Path}";
                        errors.Add(new(error.Code, configPath, error.Message));
                    }
                }
            }
        }

        if (requireFields && fieldCount == 0)
        {
            errors.Add(new(SchemaErrorCodes.PublishFieldsRequired, "pages", "A form must contain at least one supported field before it can be published."));
        }

        return errors.Count == 0 ? new(schema, []) : new(null, errors);
    }
}
