using FormPlatform.Modules.Forms.Contracts.Errors;
using System.Text.Json;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Domain.Schema;

namespace FormPlatform.Modules.Forms.Application.Schema;

public sealed record SchemaValidationIssue(string Code, string Path, string Message);

public sealed record SchemaValidationResult(FormSchema? Schema, IReadOnlyList<SchemaValidationIssue> Errors)
{
    public bool IsValid
    {
        get
        {
            return Schema is not null && Errors.Count == 0;
        }
    }
}

public sealed record SchemaDeserializationResult(FormSchema? Schema, IReadOnlyList<SchemaValidationIssue> Errors)
{
    public bool IsValid
    {
        get
        {
            return Schema is not null && Errors.Count == 0;
        }
    }
}

public sealed class FormSchemaSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = false,
        MaxDepth = SchemaDocument.MaximumDepth,
        WriteIndented = false
    };

    private static readonly HashSet<string> SchemaProperties = ["schemaVersion", "metadata", "pages"];
    private static readonly HashSet<string> MetadataProperties = ["title", "description"];
    private static readonly HashSet<string> PageProperties = ["id", "title", "sections"];
    private static readonly HashSet<string> SectionProperties = ["id", "title", "fields"];
    private static readonly HashSet<string> FieldProperties = ["id", "type", "name", "label", "configVersion", "config"];

    public string Serialize(FormSchema schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        if (schema.SchemaVersion != SchemaDocument.CurrentSchemaVersion)
        {
            throw new ArgumentException("Only schema version 2 can be serialized as a structured schema.", nameof(schema));
        }

        var canonical = schema with
        {
            Pages = schema.Pages.Select(page => page with
            {
                Sections = page.Sections.Select(section => section with
                {
                    Fields = section.Fields.Select(field => field with
                    {
                        Configuration = Canonicalize(field.Configuration)
                    }).ToArray()
                }).ToArray()
            }).ToArray()
        };

        return JsonSerializer.Serialize(canonical, Options);
    }

    public SchemaDeserializationResult Deserialize(string? json)
    {
        var errors = new List<SchemaValidationIssue>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return Invalid(SchemaErrorCodes.JsonRequired, "$", "A schema document is required.");
        }

        if (json.Length > SchemaDocument.MaximumDocumentLength)
        {
            return Invalid(SchemaErrorCodes.SizeExceeded, "$", $"Schema documents cannot exceed {SchemaDocument.MaximumDocumentLength} characters.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = SchemaDocument.MaximumDepth });
        }
        catch (JsonException)
        {
            return Invalid(SchemaErrorCodes.JsonInvalid, "$", "The schema document is not valid JSON.");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Issue(SchemaErrorCodes.RootInvalid, "$", "The schema root must be an object."));
                return new(null, errors);
            }

            CheckProperties(root, SchemaProperties, "$", errors);
            if (root.TryGetProperty("schemaVersion", out var version) == false ||
                version.ValueKind != JsonValueKind.Number ||
                version.TryGetInt32(out var schemaVersion) == false)
            {
                errors.Add(Issue(SchemaErrorCodes.VersionRequired, "schemaVersion", "A supported schemaVersion is required."));
            }
            else if (schemaVersion != SchemaDocument.CurrentSchemaVersion)
            {
                errors.Add(Issue(SchemaErrorCodes.VersionUnsupported, "schemaVersion", "Only schema version 2 has a structured schema contract."));
            }

            if (root.TryGetProperty("metadata", out var metadata) == false || metadata.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Issue(SchemaErrorCodes.MetadataInvalid, "metadata", "Metadata must be an object."));
            }
            else
            {
                CheckProperties(metadata, MetadataProperties, "metadata", errors);
                ValidateOptionalString(metadata, "title", "metadata.title", errors);
                ValidateOptionalString(metadata, "description", "metadata.description", errors);
            }

            if (root.TryGetProperty("pages", out var pages) == false || pages.ValueKind != JsonValueKind.Array)
            {
                errors.Add(Issue(SchemaErrorCodes.PagesInvalid, "pages", "Pages must be an array."));
            }
            else
            {
                ValidatePages(pages, errors);
            }

            if (errors.Count > 0)
            {
                return new(null, errors);
            }

            try
            {
                var schema = JsonSerializer.Deserialize<FormSchema>(json, Options);
                return schema is null
                    ? Invalid(SchemaErrorCodes.RootInvalid, "$", "The schema document could not be read.")
                    : new(schema, []);
            }
            catch (JsonException)
            {
                return Invalid(SchemaErrorCodes.JsonInvalid, "$", "The schema document could not be read.");
            }
        }
    }

    private static void ValidatePages(JsonElement pages, List<SchemaValidationIssue> errors)
    {
        var pageIndex = 0;
        foreach (var page in pages.EnumerateArray())
        {
            var pagePath = $"pages[{pageIndex}]";
            if (page.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Issue(SchemaErrorCodes.PageInvalid, pagePath, "Every page must be an object."));
                pageIndex++;
                continue;
            }

            CheckProperties(page, PageProperties, pagePath, errors);
            ValidateRequiredString(page, "id", $"{pagePath}.id", errors);
            ValidateRequiredString(page, "title", $"{pagePath}.title", errors);
            if (page.TryGetProperty("sections", out var sections) == false || sections.ValueKind != JsonValueKind.Array)
            {
                errors.Add(Issue(SchemaErrorCodes.SectionsInvalid, $"{pagePath}.sections", "Sections must be an array."));
                pageIndex++;
                continue;
            }

            var sectionIndex = 0;
            foreach (var section in sections.EnumerateArray())
            {
                var sectionPath = $"{pagePath}.sections[{sectionIndex}]";
                if (section.ValueKind != JsonValueKind.Object)
                {
                    errors.Add(Issue(SchemaErrorCodes.SectionInvalid, sectionPath, "Every section must be an object."));
                    sectionIndex++;
                    continue;
                }

                CheckProperties(section, SectionProperties, sectionPath, errors);
                ValidateRequiredString(section, "id", $"{sectionPath}.id", errors);
                ValidateRequiredString(section, "title", $"{sectionPath}.title", errors);
                if (section.TryGetProperty("fields", out var fields) == false || fields.ValueKind != JsonValueKind.Array)
                {
                    errors.Add(Issue(SchemaErrorCodes.FieldsInvalid, $"{sectionPath}.fields", "Fields must be an array."));
                }
                else
                {
                    ValidateFields(fields, $"{sectionPath}.fields", errors);
                }

                sectionIndex++;
            }

            pageIndex++;
        }
    }

    private static void ValidateFields(JsonElement fields, string path, List<SchemaValidationIssue> errors)
    {
        var index = 0;
        foreach (var field in fields.EnumerateArray())
        {
            var fieldPath = $"{path}[{index}]";
            if (field.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Issue(SchemaErrorCodes.FieldInvalid, fieldPath, "Every field must be an object."));
                index++;
                continue;
            }

            CheckProperties(field, FieldProperties, fieldPath, errors);
            ValidateRequiredString(field, "id", $"{fieldPath}.id", errors);
            ValidateRequiredString(field, "type", $"{fieldPath}.type", errors);
            ValidateRequiredString(field, "name", $"{fieldPath}.name", errors);
            ValidateRequiredString(field, "label", $"{fieldPath}.label", errors);
            if (field.TryGetProperty("configVersion", out var configVersion) == false ||
                configVersion.ValueKind != JsonValueKind.Number ||
                configVersion.TryGetInt32(out var version) == false ||
                version <= 0)
            {
                errors.Add(Issue(FieldErrorCodes.ConfigVersionInvalid, $"{fieldPath}.configVersion", "configVersion must be a positive integer."));
            }

            if (field.TryGetProperty("config", out var config) == false || config.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Issue(FieldErrorCodes.ConfigInvalid, $"{fieldPath}.config", "Field config must be an object."));
            }

            index++;
        }
    }

    private static void ValidateRequiredString(JsonElement parent, string property, string path, List<SchemaValidationIssue> errors)
    {
        if (parent.TryGetProperty(property, out var value) == false ||
            value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
        {
            errors.Add(Issue(SchemaErrorCodes.PropertyRequired, path, $"{property} must be a non-empty string."));
        }
    }

    private static void ValidateOptionalString(JsonElement parent, string property, string path, List<SchemaValidationIssue> errors)
    {
        if (parent.TryGetProperty(property, out var value) && value.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
        {
            errors.Add(Issue(SchemaErrorCodes.PropertyInvalid, path, $"{property} must be a string or null."));
        }
    }

    private static void CheckProperties(JsonElement element, HashSet<string> allowed, string path, List<SchemaValidationIssue> errors)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (seen.Add(property.Name) == false)
            {
                errors.Add(Issue(SchemaErrorCodes.PropertyDuplicate, path == "$" ? property.Name : $"{path}.{property.Name}", "The schema contains a duplicate property."));
            }

            if (allowed.Contains(property.Name) == false)
            {
                errors.Add(Issue(SchemaErrorCodes.PropertyUnknown, path == "$" ? property.Name : $"{path}.{property.Name}", "The schema contains an unsupported property."));
            }
        }
    }

    private static SchemaDeserializationResult Invalid(string code, string path, string message)
    {
        return new SchemaDeserializationResult(null, [Issue(code, path, message)]);
    }

    private static SchemaValidationIssue Issue(string code, string path, string message)
    {
        return new SchemaValidationIssue(code, path, message);
    }

    private static JsonElement Canonicalize(JsonElement element)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            WriteCanonical(element, writer);
        }

        using var document = JsonDocument.Parse(stream.ToArray());
        return document.RootElement.Clone();
    }

    private static void WriteCanonical(JsonElement element, Utf8JsonWriter writer)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject().OrderBy(property => property.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Name);
                    WriteCanonical(property.Value, writer);
                }
                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    WriteCanonical(item, writer);
                }
                writer.WriteEndArray();
                break;
            default:
                element.WriteTo(writer);
                break;
        }
    }
}
