using FormPlatform.Integration.Contracts.TokenExchange;
using System.Text.Json.Serialization;

namespace FormPlatform.Integration.Contracts.Integrations;

public sealed record CreateIntegrationRequest(
	[property: JsonPropertyName("name")] string Name,
	[property: JsonPropertyName("clientIdentifier")] string ClientIdentifier,
	[property: JsonPropertyName("permissions")] IReadOnlyList<string>? Permissions = null,
	[property: JsonPropertyName("audiences")] IReadOnlyList<string>? Audiences = null);

public sealed record IntegrationCreatedResponse(
	[property: JsonPropertyName("integration")] IntegrationResponse Integration,
	[property: JsonPropertyName("credential")] IntegrationCredentialIssue Credential);

public sealed record IntegrationCredentialRequest(
	[property: JsonPropertyName("expiresAtUtc")] DateTime? ExpiresAtUtc = null);

public sealed record UpdateIntegrationRequest(
	[property: JsonPropertyName("name")] string Name);

public sealed record IntegrationStatusRequest(
	[property: JsonPropertyName("status")] string Status);

public sealed record ReplaceIntegrationPermissionsRequest(
	[property: JsonPropertyName("permissions")] IReadOnlyList<string> Permissions);

public sealed record IntegrationResponse(
	[property: JsonPropertyName("integrationId")] Guid IntegrationId,
	[property: JsonPropertyName("tenantId")] Guid TenantId,
	[property: JsonPropertyName("name")] string Name,
	[property: JsonPropertyName("clientIdentifier")] string ClientIdentifier,
	[property: JsonPropertyName("status")] string Status,
	[property: JsonPropertyName("permissions")] IReadOnlyList<string> Permissions,
	[property: JsonPropertyName("audiences")] IReadOnlyList<string> Audiences,
	[property: JsonPropertyName("createdAtUtc")] DateTime CreatedAtUtc,
	[property: JsonPropertyName("updatedAtUtc")] DateTime UpdatedAtUtc);

public static class IntegrationPermissionCodes
{
	public const string FormMetadataRead = "form.metadata.read";
	public const string FormRuntimeAccess = "form.runtime.access";
	public const string SubmissionCreate = "submission.create";
	public const string SubmissionRead = "submission.read";
	public const string TenantFormManagement = "form.tenant.manage";
	public const string PlatformFormManagement = "form.platform.manage";
	public const string PlatformAdminProvisioning = "identity.platform_admin.provision";
	public const string TenantAdminProvisioning = "identity.tenant_admin.provision";
}

public static class IntegrationErrorCodes
{
	public const string InvalidRegistration = "integration.invalid_registration";
	public const string TenantUnavailable = "integration.tenant_unavailable";
	public const string ClientIdentifierConflict = "integration.client_identifier_conflict";
	public const string NotFound = "integration.not_found";
	public const string Inactive = "integration.inactive";
	public const string PermissionDenied = "integration.permission_denied";
	public const string InvalidClientCredentials = "integration.invalid_client_credentials";
	public const string InvalidExternalAssertion = "integration.invalid_external_assertion";
}
