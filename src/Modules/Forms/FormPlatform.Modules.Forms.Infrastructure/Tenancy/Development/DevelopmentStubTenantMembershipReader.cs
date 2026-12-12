using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.TenantManagement.Contracts;

namespace FormPlatform.Infrastructure.Tenancy.Development;

/// <summary>Permissive membership reader for Development only.</summary>
public sealed class DevelopmentStubTenantMembershipReader : ITenantMembershipReader
{
	public Task<TenantMembershipCheckResult> CheckMembershipAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		// TODO: Replace with a persistent TenantManagement membership adapter.
		var result = new TenantMembershipCheckResult(
			TenantMembershipAccessStatus.Active,
			TenantRole.TenantMember);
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
