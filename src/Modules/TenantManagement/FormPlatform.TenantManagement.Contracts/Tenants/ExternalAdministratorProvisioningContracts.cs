using System.Text.Json.Serialization;

namespace FormPlatform.TenantManagement.Contracts.Tenants;

public sealed record ExternalAdministratorProvisioningResponse(
	[property: JsonPropertyName("platformUserId")] Guid PlatformUserId,
	[property: JsonPropertyName("tenantId")] Guid? TenantId,
	[property: JsonPropertyName("provisioningType")] string ProvisioningType);
