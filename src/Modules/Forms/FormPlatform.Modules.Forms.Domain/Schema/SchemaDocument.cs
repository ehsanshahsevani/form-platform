using System.Text.Json;

namespace FormPlatform.Modules.Forms.Domain.Schema;

/// <summary>Performs lightweight, provider-independent checks before schema JSON is stored on a version.</summary>
public static class SchemaDocument
{
    public const int LegacySchemaVersion = 1;
    public const int CurrentSchemaVersion = 2;
    public const int MaximumDocumentLength = 262_144;
    public const int MaximumDepth = 32;

    public static bool TryGetVersion(string? json, out int version)
    {
        version = 0;
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaximumDocumentLength)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MaximumDepth });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (root.TryGetProperty("schemaVersion", out var schemaVersion) == false)
            {
                version = LegacySchemaVersion;
                return true;
            }

            if (schemaVersion.ValueKind != JsonValueKind.Number || schemaVersion.TryGetInt32(out version) == false)
            {
                version = 0;
                return false;
            }

            return version is LegacySchemaVersion or CurrentSchemaVersion;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool IsValid(string? json)
    {
        if (TryGetVersion(json, out var version) == false)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json!, new JsonDocumentOptions { MaxDepth = MaximumDepth });
            var root = document.RootElement;
            if (root.TryGetProperty("metadata", out var metadata) == false || metadata.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            return version == LegacySchemaVersion
                ? IsLegacyShapeValid(root)
                : IsStructuredShapeValid(root);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool IsLegacyShapeValid(JsonElement root)
    {
        if (root.TryGetProperty("fields", out var fields) == false || fields.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in fields.EnumerateArray())
        {
            if (field.ValueKind != JsonValueKind.Object ||
                TryReadNonEmptyString(field, "id", out var id) == false ||
                TryReadNonEmptyString(field, "type", out _) == false ||
                TryReadNonEmptyString(field, "name", out _) == false ||
                TryReadConfiguration(field, "config", "configuration", out var configuration) == false ||
                configuration.ValueKind != JsonValueKind.Object || identifiers.Add(id) == false)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsStructuredShapeValid(JsonElement root)
    {
        if (root.TryGetProperty("pages", out var pages) == false || pages.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var page in pages.EnumerateArray())
        {
            if (page.ValueKind != JsonValueKind.Object ||
                TryReadNonEmptyString(page, "id", out _) == false ||
                page.TryGetProperty("sections", out var sections) == false || sections.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var section in sections.EnumerateArray())
            {
                if (section.ValueKind != JsonValueKind.Object ||
                    TryReadNonEmptyString(section, "id", out _) == false ||
                    section.TryGetProperty("fields", out var fields) == false || fields.ValueKind != JsonValueKind.Array)
                {
                    return false;
                }

                foreach (var field in fields.EnumerateArray())
                {
                    if (field.ValueKind != JsonValueKind.Object ||
                        TryReadNonEmptyString(field, "id", out _) == false ||
                        TryReadNonEmptyString(field, "type", out _) == false ||
                        TryReadNonEmptyString(field, "name", out _) == false ||
                        TryReadNonEmptyString(field, "label", out _) == false ||
                        field.TryGetProperty("configVersion", out var configVersion) == false ||
                        configVersion.ValueKind != JsonValueKind.Number || configVersion.TryGetInt32(out var number) == false || number <= 0 ||
                        field.TryGetProperty("config", out var config) == false || config.ValueKind != JsonValueKind.Object)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private static bool TryReadNonEmptyString(JsonElement parent, string name, out string value)
    {
        value = string.Empty;
        if (parent.TryGetProperty(name, out var element) == false || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString() ?? string.Empty;
        return string.IsNullOrWhiteSpace(value) == false;
    }

    private static bool TryReadConfiguration(JsonElement parent, string first, string second, out JsonElement value)
    {
        if (parent.TryGetProperty(first, out value) || parent.TryGetProperty(second, out value))
        {
            return value.ValueKind == JsonValueKind.Object;
        }

        return false;
    }
}
