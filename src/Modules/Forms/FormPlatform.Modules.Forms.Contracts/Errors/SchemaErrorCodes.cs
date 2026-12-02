namespace FormPlatform.Modules.Forms.Contracts.Errors;

public static class SchemaErrorCodes
{
	public const string JsonRequired = "schema.json.required";
	public const string JsonInvalid = "schema.json.invalid";
	public const string SizeExceeded = "schema.size.exceeded";
	public const string SizeInvalid = "schema.size.invalid";
	public const string RootInvalid = "schema.root.invalid";
	public const string VersionRequired = "schema.version.required";
	public const string VersionUnsupported = "schema.version.unsupported";
	public const string MetadataInvalid = "schema.metadata.invalid";
	public const string PagesInvalid = "schema.pages.invalid";
	public const string PageInvalid = "schema.page.invalid";
	public const string PageIdDuplicate = "schema.page.id.duplicate";
	public const string SectionsInvalid = "schema.sections.invalid";
	public const string SectionInvalid = "schema.section.invalid";
	public const string SectionIdDuplicate = "schema.section.id.duplicate";
	public const string FieldsInvalid = "schema.fields.invalid";
	public const string FieldInvalid = "schema.field.invalid";
	public const string PropertyRequired = "schema.property.required";
	public const string PropertyInvalid = "schema.property.invalid";
	public const string PropertyDuplicate = "schema.property.duplicate";
	public const string PropertyUnknown = "schema.property.unknown";
	public const string PublishFieldsRequired = "schema.publish.fields.required";
}
