using FormPlatform.Identity.Contracts.Users;
using FormPlatform.TenantManagement.Contracts.Memberships;
using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.TenantManagement.Infrastructure.Persistence;

internal sealed class EfTenantManagementReader(TenantManagementDbContext db) : ITenantMembershipReader, ITenantDirectoryReader, IManagementScopeAccessChecker, IPlatformRoleReader
{
	public async Task<IReadOnlyList<TenantMembershipDto>> ReadActiveMembershipsAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.PlatformUserId == platformUserId)
			.Where(membership => membership.Status == MembershipStatus.Active)
			.Join(db.Tenants, membership => membership.TenantId, tenant => tenant.Id, (membership, tenant) => new { membership, tenant })
			.Where(item => item.tenant.Status == TenantStatus.Active)
			.Select(item => new TenantMembershipDto(
				item.membership.Id,
				item.tenant.Id,
				item.membership.PlatformUserId,
				TenantMembershipStatus.Active,
				(TenantRole)item.membership.Role,
				item.membership.CreatedAtUtc,
				item.tenant.Code,
				item.tenant.Name))
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<TenantMembershipDto>> ReadInvitedMembershipsAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.PlatformUserId == platformUserId)
			.Where(membership => membership.Status == MembershipStatus.Invited)
			.Join(db.Tenants, membership => membership.TenantId, tenant => tenant.Id, (membership, tenant) => new { membership, tenant })
			.Where(item => item.tenant.Status == TenantStatus.Active)
			.Select(item => new TenantMembershipDto(
				item.membership.Id,
				item.tenant.Id,
				item.membership.PlatformUserId,
				TenantMembershipStatus.Invited,
				(TenantRole)item.membership.Role,
				item.membership.CreatedAtUtc,
				item.tenant.Code,
				item.tenant.Name))
			.ToListAsync(cancellationToken);
	}

	public async Task<TenantMembershipCheckResult> CheckMembershipAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		var membership = await db.Memberships
			.Where(item => item.TenantId == tenantId)
			.Where(item => item.PlatformUserId == platformUserId)
			.SingleOrDefaultAsync(cancellationToken);
		if (membership is null)
		{
			return new TenantMembershipCheckResult(TenantMembershipAccessStatus.NotFound, null);
		}

		if (membership.Status != MembershipStatus.Active)
		{
			return new TenantMembershipCheckResult(TenantMembershipAccessStatus.Inactive, null);
		}

		var tenantIsActive = await db.Tenants
			.Where(tenant => tenant.Id == tenantId)
			.Where(tenant => tenant.Status == TenantStatus.Active)
			.AnyAsync(cancellationToken);
		if (tenantIsActive == false)
		{
			return new TenantMembershipCheckResult(TenantMembershipAccessStatus.Inactive, null);
		}

		return new TenantMembershipCheckResult(TenantMembershipAccessStatus.Active, (TenantRole)membership.Role);
	}

	public async Task<TenantAvailabilityStatus> ReadAvailabilityAsync(
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		var tenant = await db.Tenants
			.Where(item => item.Id == tenantId)
			.SingleOrDefaultAsync(cancellationToken);
		if (tenant is null)
		{
			return TenantAvailabilityStatus.NotFound;
		}

		return tenant.Status == TenantStatus.Active
			? TenantAvailabilityStatus.Active
			: TenantAvailabilityStatus.NotFound;
	}

	public async Task<bool> HasActiveTenantScopeAsync(
		Guid platformUserId,
		Guid tenantId,
		string tenantRole,
		CancellationToken cancellationToken)
	{
		if (Enum.TryParse<TenantRole>(tenantRole, out var expectedRole) == false)
		{
			return false;
		}

		var result = await CheckMembershipAsync(tenantId, platformUserId, cancellationToken);
		return result.Status == TenantMembershipAccessStatus.Active && result.Role == expectedRole;
	}

	public async Task<bool> HasPlatformAdminScopeAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		return await db.PlatformRoles
			.Where(role => role.PlatformUserId == platformUserId)
			.Where(role => role.Role == (int)PlatformRole.PlatformAdmin)
			.AnyAsync(cancellationToken);
	}

	public async Task<IReadOnlyCollection<PlatformRole>> ReadRolesAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		var roles = await db.PlatformRoles
			.Where(role => role.PlatformUserId == platformUserId)
			.Select(role => role.Role)
			.ToListAsync(cancellationToken);
		return roles.Select(role => (PlatformRole)role).ToArray();
	}
}
