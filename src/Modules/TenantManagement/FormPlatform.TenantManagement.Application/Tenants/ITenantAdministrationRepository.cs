using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;

namespace FormPlatform.TenantManagement.Application.Tenants;

public interface ITenantAdministrationRepository
{
	Task AddTenantAsync(Tenant tenant, CancellationToken cancellationToken);
	Task AddMembershipAsync(TenantMembership membership, CancellationToken cancellationToken);
	Task<Tenant?> FindTenantAsync(Guid tenantId, CancellationToken cancellationToken);
	Task<IReadOnlyList<Tenant>> ListTenantsAsync(CancellationToken cancellationToken);
	Task<TenantMembership?> FindMembershipAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken);
	Task<TenantMembership?> FindMembershipByIdAsync(
		Guid tenantId,
		Guid membershipId,
		CancellationToken cancellationToken);
	Task<IReadOnlyList<TenantMembership>> ListMembershipsAsync(
		Guid tenantId,
		CancellationToken cancellationToken);
	Task SaveChangesAsync(CancellationToken cancellationToken);
	Task<bool> TenantCodeExistsAsync(string code, CancellationToken cancellationToken);
	Task<int> CountActiveTenantAdminsAsync(Guid tenantId, CancellationToken cancellationToken);
}
