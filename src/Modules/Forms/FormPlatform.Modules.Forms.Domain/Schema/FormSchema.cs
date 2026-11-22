using System.Text.Json;
using System.Text.Json.Serialization;

namespace FormPlatform.Modules.Forms.Domain.Schema;

public sealed record FormSchema(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("metadata")] FormSchemaMetadata Metadata,
    [property: JsonPropertyName("pages")] IReadOnlyList<FormPageDefinition> Pages);

public sealed record FormSchemaMetadata(
    [property: JsonPropertyName("title"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Title,
    [property: JsonPropertyName("description"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Description);

public sealed record FormPageDefinition(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("sections")] IReadOnlyList<FormSectionDefinition> Sections);

public sealed record FormSectionDefinition(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("fields")] IReadOnlyList<FormFieldDefinition> Fields);

public sealed record FormFieldDefinition(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("configVersion")] int ConfigVersion,
    [property: JsonPropertyName("config")] JsonElement Configuration);

public enum FieldDataType
{
    String,
    Number
}
