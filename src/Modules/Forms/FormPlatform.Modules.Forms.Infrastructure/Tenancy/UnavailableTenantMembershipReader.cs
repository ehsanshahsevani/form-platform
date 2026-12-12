using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.TenantManagement.Contracts;

namespace FormPlatform.Infrastructure.Tenancy;

public sealed class UnavailableTenantMembershipReader : ITenantMembershipReader
{
	public Task<TenantMembershipCheckResult> CheckMembershipAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		var result = new TenantMembershipCheckResult(
			TenantMembershipAccessStatus.Unavailable,
			null);
		return Task.FromResult(result);
	}

	public Task<IReadOnlyList<TenantMembershipDto>> ReadActiveMembershipsAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		IReadOnlyList<TenantMembershipDto> result = Array.Empty<TenantMembershipDto>();
		return Task.FromResult(result);
	}

	public Task<IReadOnlyList<TenantMembershipDto>> ReadInvitedMembershipsAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		IReadOnlyList<TenantMembershipDto> result = Array.Empty<TenantMembershipDto>();
		return Task.FromResult(result);
	}
}
