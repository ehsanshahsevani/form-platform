using System.Text.Json;
using FormPlatform.Modules.Forms.Application.Fields;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Domain.Schema;
using Xunit;

namespace FormPlatform.Modules.Forms.UnitTests;

public sealed class FormSchemaTests
{
	private readonly FormSchemaSerializer _serializer = new();
	private readonly LegacySchemaMigrator _migrator = new();
	private readonly IFieldTypeRegistry _registry = new FieldTypeRegistry(
		[new TextFieldTypeDefinition(), new NumberFieldTypeDefinition()]);
	private IFormSchemaValidator Validator
	{
		get
		{
			return new FormSchemaValidator(_registry, _serializer, _migrator);
		}
	}

	[Fact]
	public void Structured_schema_deserializes_and_round_trips_deterministically()
	{
		var result = _serializer.Deserialize(ValidSchema);
		Assert.True(result.IsValid);
		Assert.Equal(2, result.Schema!.SchemaVersion);
		Assert.Equal("field", result.Schema.Pages[0].Sections[0].Fields[0].Id);
		Assert.Equal(ValidSchema, _serializer.Serialize(result.Schema));
	}

	[Fact]
	public void Serializer_sorts_configuration_keys_without_changing_field_order()
	{
		const string input = """{"schemaVersion":2,"metadata":{},"pages":[{"id":"p","title":"P","sections":[{"id":"s","title":"S","fields":[{"id":"f","type":"standard.text","name":"name","label":"Name","configVersion":1,"config":{"maxLength":10,"required":true}}]}]}]}""";
		var schema = _serializer.Deserialize(input).Schema!;

		var serialized = _serializer.Serialize(schema);

		Assert.Contains("\"config\":{\"maxLength\":10,\"required\":true}", serialized);
		Assert.Equal(schema.Pages[0].Sections[0].Fields[0].Id, _serializer.Deserialize(serialized).Schema!.Pages[0].Sections[0].Fields[0].Id);
	}

	[Theory]
	[InlineData("not json", "schema.json.invalid")]
	[InlineData("null", "schema.root.invalid")]
	[InlineData("{\"schemaVersion\":3,\"metadata\":{},\"pages\":[]}", "schema.version.unsupported")]
	[InlineData("{\"schemaVersion\":2,\"pages\":[]}", "schema.metadata.invalid")]
	[InlineData("{\"schemaVersion\":2,\"metadata\":{},\"pages\":[null]}", "schema.page.invalid")]
	[InlineData("{\"schemaVersion\":2,\"metadata\":{},\"pages\":[{\"id\":\"p\",\"title\":\"P\",\"sections\":[null]}]}", "schema.section.invalid")]
	[InlineData("{\"schemaVersion\":2,\"metadata\":{},\"pages\":[{\"id\":\"p\",\"title\":\"P\",\"sections\":[{\"id\":\"s\",\"title\":\"S\",\"fields\":[{}]}]}]}", "schema.property.required")]
	public void Deserializer_returns_structured_errors_for_invalid_documents(string json, string expectedCode)
	{
		var result = _serializer.Deserialize(json);

		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, error => error.Code == expectedCode);
	}

	[Fact]
	public void Schema_validator_reports_all_duplicate_identifiers_and_names()
	{
		const string duplicate = """{"schemaVersion":2,"metadata":{},"pages":[{"id":"p","title":"One","sections":[{"id":"s","title":"One","fields":[{"id":"same","type":"standard.text","name":"Email","label":"Email","configVersion":1,"config":{}},{"id":"same","type":"standard.number","name":"email","label":"Other","configVersion":1,"config":{}}]}]},{"id":"p","title":"Two","sections":[{"id":"s","title":"Two","fields":[]}]}]}""";

		var result = Validator.ValidateDraft(duplicate);

		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, error => error.Code == "schema.page.id.duplicate");
		Assert.Contains(result.Errors, error => error.Code == "schema.section.id.duplicate");
		Assert.Contains(result.Errors, error => error.Code == "field.id.duplicate");
		Assert.Contains(result.Errors, error => error.Code == "field.name.duplicate");
	}

	[Fact]
	public void Draft_can_be_empty_but_publish_requires_a_supported_field()
	{
		const string empty = """{"schemaVersion":2,"metadata":{},"pages":[]}""";

		Assert.True(Validator.ValidateDraft(empty).IsValid);
		var publish = Validator.ValidateForPublish(empty);
		Assert.False(publish.IsValid);
		Assert.Contains(publish.Errors, error => error.Code == "schema.publish.fields.required");
	}

	[Fact]
	public void Validator_rejects_unknown_types_and_unsupported_configuration_versions()
	{
		var unknownType = Validator.ValidateDraft(ValidSchema.Replace("standard.text", "plugin.unknown", StringComparison.Ordinal));
		Assert.Contains(unknownType.Errors, error => error.Code == "field.type.unknown");

		var unknownConfig = Validator.ValidateDraft(ValidSchema.Replace("\"configVersion\":1", "\"configVersion\":2", StringComparison.Ordinal));
		Assert.Contains(unknownConfig.Errors, error => error.Code == "field.config.version.unsupported");
	}

	[Fact]
	public void Legacy_schema_migration_is_deterministic_and_preserves_field_data()
	{
		const string legacy = """{"metadata":{"title":"Old form","description":"Legacy"},"fields":[{"id":"legacy-id","type":"text","name":"fullName","configuration":{"required":true,"minLength":2}}]}""";

		var first = _migrator.Migrate(legacy);
		var second = _migrator.Migrate(legacy);

		Assert.True(first.IsValid);
		Assert.Equal("legacy-page", first.Schema!.Pages[0].Id);
		Assert.Equal("legacy-section", first.Schema.Pages[0].Sections[0].Id);
		var field = first.Schema.Pages[0].Sections[0].Fields[0];
		Assert.Equal("legacy-id", field.Id);
		Assert.Equal("standard.text", field.Type);
		Assert.Equal("fullName", field.Name);
		Assert.Equal("fullName", field.Label);
		using var serialized = JsonDocument.Parse(_serializer.Serialize(first.Schema));
		var serializedField = serialized.RootElement.GetProperty("pages")[0].GetProperty("sections")[0].GetProperty("fields")[0];
		Assert.Equal("{\"minLength\":2,\"required\":true}", serializedField.GetProperty("config").GetRawText());
		Assert.Equal(_serializer.Serialize(first.Schema), _serializer.Serialize(second.Schema!));
		Assert.True(Validator.ValidateForPublish(legacy).IsValid);
	}

	[Theory]
	[InlineData("custom.text")]
	[InlineData("select")]
	public void Legacy_migration_rejects_types_that_cannot_be_mapped(string type)
	{
		var legacy = $"{{\"metadata\":{{}},\"fields\":[{{\"id\":\"f\",\"type\":\"{type}\",\"name\":\"name\",\"config\":{{}}}}]}}";

		var result = _migrator.Migrate(legacy);

		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, error => error.Code == "legacy.field.type.unsupported");
	}

	[Fact]
	public void Legacy_migration_rejects_properties_that_would_be_lost()
	{
		const string legacy = """{"metadata":{"theme":"blue"},"fields":[]}""";

		var result = _migrator.Migrate(legacy);

		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, error => error.Code == "legacy.property.unsupported");
	}

	[Theory]
	[InlineData("{\"required\":\"yes\"}", "field.config.type.invalid")]
	[InlineData("{\"minLength\":-1}", "field.config.type.invalid")]
	[InlineData("{\"maxLength\":0}", "field.config.type.invalid")]
	[InlineData("{\"minLength\":8,\"maxLength\":2}", "field.config.range.invalid")]
	[InlineData("{\"unknown\":true}", "field.config.property.unknown")]
	public void Text_configuration_rejects_invalid_values(string config, string expectedCode)
	{
		using var document = JsonDocument.Parse(config);
		var errors = new TextFieldTypeDefinition().ValidateConfiguration(document.RootElement);
		Assert.Contains(errors, error => error.Code == expectedCode);
	}

	[Theory]
	[InlineData("{\"min\":\"1\"}", "field.config.type.invalid")]
	[InlineData("{\"min\":10,\"max\":2}", "field.config.range.invalid")]
	[InlineData("{\"integerOnly\":1}", "field.config.type.invalid")]
	[InlineData("{\"currency\":true}", "field.config.property.unknown")]
	[InlineData("{\"min\":0.2,\"max\":0.8,\"integerOnly\":true}", "field.config.range.empty")]
	public void Number_configuration_rejects_invalid_values(string config, string expectedCode)
	{
		using var document = JsonDocument.Parse(config);
		var errors = new NumberFieldTypeDefinition().ValidateConfiguration(document.RootElement);
		Assert.Contains(errors, error => error.Code == expectedCode);
	}

	[Fact]
	public void Registry_exposes_builtin_types_and_rejects_duplicate_registration()
	{
		Assert.True(_registry.TryGet("standard.text", out var text));
		Assert.Equal(FieldDataType.String, text!.DataType);
		Assert.True(_registry.TryGet("standard.number", out var number));
		Assert.Equal(FieldDataType.Number, number!.DataType);
		Assert.False(_registry.TryGet("unknown", out _));
		Assert.Equal(new[] { "standard.number", "standard.text" }, _registry.GetAll().Select(type => type.Code));
		Assert.Throws<ArgumentException>(() => new FieldTypeRegistry([new TextFieldTypeDefinition(), new TextFieldTypeDefinition()]));
	}

	[Fact]
	public void Oversized_documents_are_rejected_before_parsing()
	{
		var oversized = new string(' ', SchemaDocument.MaximumDocumentLength + 1);

		var result = Validator.ValidateDraft(oversized);

		Assert.False(result.IsValid);
		Assert.Equal("schema.size.invalid", result.Errors[0].Code);
	}

	private const string ValidSchema = """{"schemaVersion":2,"metadata":{"title":"Example"},"pages":[{"id":"page-1","title":"General","sections":[{"id":"section-1","title":"Details","fields":[{"id":"field","type":"standard.text","name":"fullName","label":"Full Name","configVersion":1,"config":{"required":true}}]}]}]}""";
}
