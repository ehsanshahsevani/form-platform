using System.Text.Json;

namespace FormPlatform.Modules.Forms.Contracts.Forms;

public sealed record CreateFormRequest(string Code, string Name, string? Description);

public sealed record CreatePlatformFormRequest(
	string Code,
	string Name,
	string? Description,
	string Namespace,
	string LocationKey);

public sealed record FormResponse(
	Guid Id,
	Guid? TenantId,
	string Code,
	string Name,
	string? Description,
	string Status,
	DateTime CreatedAtUtc,
	DateTime UpdatedAtUtc,
	string? Namespace = null,
	string? LocationKey = null,
	Guid? BaseFormId = null,
	Guid? BaseFormVersionId = null);

public sealed record CreateVersionRequest(
	string? Schema,
	string AccessMode = "AuthenticatedIntegration");

public sealed record CreatePlatformVersionRequest(string? Schema);

public sealed record UpdateVersionRequest(string? Schema);

public sealed record VersionResponse(
	Guid Id,
	Guid FormId,
	int VersionNumber,
	int SchemaVersion,
	string Status,
	string AccessMode,
	string Schema,
	DateTime CreatedAtUtc,
	DateTime? PublishedAtUtc);

public sealed record RuntimeFormResponse(
	Guid FormId,
	Guid VersionId,
	int VersionNumber,
	int SchemaVersion,
	JsonElement Schema);

public sealed record CreateSubmissionRequest(JsonElement? Data);

public sealed record SubmissionResponse(
	Guid Id,
	Guid TenantId,
	Guid FormId,
	Guid FormVersionId,
	JsonElement Data,
	string? ExternalSubjectId,
	Guid? IntegrationId,
	string? Issuer,
	DateTime CreatedAtUtc);

public sealed record FieldTypeResponse(
	string Code,
	string DataType,
	int ConfigVersion,
	IReadOnlyList<FieldConfigurationPropertyResponse> ConfigurationProperties,
	JsonElement DefaultConfiguration);

public sealed record FieldConfigurationPropertyResponse(
	string Name,
	string DataType,
	bool Required,
	JsonElement? DefaultValue);
