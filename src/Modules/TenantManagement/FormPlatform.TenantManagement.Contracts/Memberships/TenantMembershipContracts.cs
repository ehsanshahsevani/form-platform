using System.Text.Json.Serialization;

namespace FormPlatform.TenantManagement.Contracts.Memberships;

[JsonConverter(typeof(JsonStringEnumConverter<TenantMembershipStatus>))]
public enum TenantMembershipStatus
{
	Invited = 0,
	Active = 1,
	Suspended = 2,
	Revoked = 3
}

[JsonConverter(typeof(JsonStringEnumConverter<TenantRole>))]
public enum TenantRole
{
	TenantAdmin = 1,
	TenantMember = 2
}

public sealed record TenantMembershipDto(
	[property: JsonPropertyName("membershipId")] Guid MembershipId,
	[property: JsonPropertyName("tenantId")] Guid TenantId,
	[property: JsonPropertyName("platformUserId")] Guid PlatformUserId,
	[property: JsonPropertyName("status")] TenantMembershipStatus Status,
	[property: JsonPropertyName("role")] TenantRole Role,
	[property: JsonPropertyName("createdAtUtc")] DateTime CreatedAtUtc,
	[property: JsonPropertyName("tenantCode")] string TenantCode,
	[property: JsonPropertyName("tenantName")] string TenantName);

public sealed record TenantMembershipCheckResult(
	TenantMembershipAccessStatus Status,
	TenantRole? Role);

[JsonConverter(typeof(JsonStringEnumConverter<TenantMembershipAccessStatus>))]
public enum TenantMembershipAccessStatus
{
	Active = 1,
	NotFound = 2,
	Inactive = 3,
	Unavailable = 4
}

public interface ITenantMembershipReader
{
	Task<IReadOnlyList<TenantMembershipDto>> ReadActiveMembershipsAsync(
		Guid platformUserId,
		CancellationToken cancellationToken);

	Task<IReadOnlyList<TenantMembershipDto>> ReadInvitedMembershipsAsync(
		Guid platformUserId,
		CancellationToken cancellationToken);

	Task<TenantMembershipCheckResult> CheckMembershipAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken);
}

public enum TenantAvailabilityStatus
{
	Active = 1,
	NotFound = 2,
	Unavailable = 3
}

public interface ITenantDirectoryReader
{
	Task<TenantAvailabilityStatus> ReadAvailabilityAsync(
		Guid tenantId,
		CancellationToken cancellationToken);
}
