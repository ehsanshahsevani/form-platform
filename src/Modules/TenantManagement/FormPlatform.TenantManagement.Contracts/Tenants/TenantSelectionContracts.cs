using FormPlatform.TenantManagement.Contracts.Memberships;
using System.Text.Json.Serialization;

namespace FormPlatform.TenantManagement.Contracts.Tenants;

public sealed record TenantSelectionOption(
	[property: JsonPropertyName("tenantId")] Guid TenantId,
	[property: JsonPropertyName("code")] string Code,
	[property: JsonPropertyName("name")] string Name,
	[property: JsonPropertyName("role")] TenantRole Role,
	[property: JsonPropertyName("status")] TenantMembershipStatus Status = TenantMembershipStatus.Active);

public sealed record TenantSelectionRequest(
	[property: JsonPropertyName("selectionTicket")] string SelectionTicket,
	[property: JsonPropertyName("tenantId")] Guid TenantId);

public sealed record PlatformScopeSelectionRequest(
	[property: JsonPropertyName("selectionTicket")] string SelectionTicket);
