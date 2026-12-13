using FormPlatform.TenantManagement.Domain.Memberships;

namespace FormPlatform.TenantManagement.Application.Memberships;

public interface ITenantMembershipStore
{
	Task<IReadOnlyList<TenantMembership>> ReadActiveByPlatformUserIdAsync(
		Guid platformUserId,
		CancellationToken cancellationToken);

	Task<TenantMembership?> FindAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken);
}
