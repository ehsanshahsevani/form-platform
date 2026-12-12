using FormPlatform.TenantManagement.Application;
using FormPlatform.TenantManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.TenantManagement.Infrastructure;

internal sealed class EfTenantMembershipStore(TenantManagementDbContext db) : ITenantMembershipStore
{
	public async Task<IReadOnlyList<TenantMembership>> ReadActiveByPlatformUserIdAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.PlatformUserId == platformUserId)
			.Where(membership => membership.Status == MembershipStatus.Active)
			.ToListAsync(cancellationToken);
	}

	public async Task<TenantMembership?> FindAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.TenantId == tenantId)
			.Where(membership => membership.PlatformUserId == platformUserId)
			.SingleOrDefaultAsync(cancellationToken);
	}
}
