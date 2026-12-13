using System.Text.Json.Serialization;

namespace FormPlatform.TenantManagement.Contracts.Tenants;

public sealed record CreateTenantRequest(
	[property: JsonPropertyName("code")] string Code,
	[property: JsonPropertyName("name")] string Name);

public sealed record UpdateTenantRequest(
	[property: JsonPropertyName("name")] string Name);

public sealed record TenantResponse(
	[property: JsonPropertyName("tenantId")] Guid TenantId,
	[property: JsonPropertyName("code")] string Code,
	[property: JsonPropertyName("name")] string Name,
	[property: JsonPropertyName("status")] string Status,
	[property: JsonPropertyName("createdAtUtc")] DateTime CreatedAtUtc);

public sealed record InviteTenantMemberRequest(
	[property: JsonPropertyName("phoneNumber")] string PhoneNumber,
	[property: JsonPropertyName("role")] string Role);

public sealed record ChangeTenantMemberRoleRequest(
	[property: JsonPropertyName("role")] string Role);

public sealed record ChangeTenantMemberStatusRequest(
	[property: JsonPropertyName("status")] string Status);

public sealed record AcceptTenantInvitationRequest(
	[property: JsonPropertyName("selectionTicket")] string SelectionTicket,
	[property: JsonPropertyName("tenantId")] Guid TenantId);

public sealed record TenantMemberResponse(
	[property: JsonPropertyName("membershipId")] Guid MembershipId,
	[property: JsonPropertyName("platformUserId")] Guid PlatformUserId,
	[property: JsonPropertyName("phoneNumber")] string PhoneNumber,
	[property: JsonPropertyName("role")] string Role,
	[property: JsonPropertyName("status")] string Status,
	[property: JsonPropertyName("createdAtUtc")] DateTime CreatedAtUtc);

