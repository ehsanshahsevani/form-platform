namespace FormPlatform.Modules.Forms.Contracts.Errors;

public static class SubmissionErrorCodes
{
	public const string NotFound = "Submissions.NotFound";
	public const string VersionNotPublished = "Submissions.VersionNotPublished";
	public const string RespondentNotAuthorized = "submissions.respondent.unauthorized";
	public const string InvalidData = "Submissions.InvalidData";
	public const string PublishedSchemaInvalid = "Submissions.PublishedSchemaInvalid";
	public const string DataObjectRequired = "submission.data.object.required";
	public const string DataPropertyDuplicate = "submission.data.property.duplicate";
	public const string DataPropertyUnknown = "submission.data.property.unknown";
	public const string FieldRequired = "submission.field.required";
	public const string FieldTypeInvalid = "submission.field.type.invalid";
	public const string FieldValueTooShort = "submission.field.value.too_short";
	public const string FieldValueTooLong = "submission.field.value.too_long";
	public const string FieldValueOutOfRange = "submission.field.value.out_of_range";
	public const string FieldIntegerRequired = "submission.field.integer.required";
	public const string FieldValueNotAllowed = "submission.field.value.not_allowed";
	public const string FieldValueDuplicate = "submission.field.value.duplicate";
}
