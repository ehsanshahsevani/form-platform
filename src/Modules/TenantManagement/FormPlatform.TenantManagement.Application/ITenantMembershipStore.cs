using FormPlatform.TenantManagement.Domain;

namespace FormPlatform.TenantManagement.Application;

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
