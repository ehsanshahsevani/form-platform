using FormPlatform.TenantManagement.Application.Tenants;
using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.TenantManagement.Infrastructure.Persistence;

internal sealed class EfTenantAdministrationRepository(TenantManagementDbContext db) : ITenantAdministrationRepository
{
	public async Task AddTenantAsync(Tenant tenant, CancellationToken cancellationToken)
	{
		await db.Tenants.AddAsync(tenant, cancellationToken);
	}

	public async Task AddMembershipAsync(TenantMembership membership, CancellationToken cancellationToken)
	{
		await db.Memberships.AddAsync(membership, cancellationToken);
	}

	public async Task<Tenant?> FindTenantAsync(Guid tenantId, CancellationToken cancellationToken)
	{
		return await db.Tenants
			.Where(tenant => tenant.Id == tenantId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<Tenant>> ListTenantsAsync(CancellationToken cancellationToken)
	{
		return await db.Tenants
			.OrderBy(tenant => tenant.CreatedAtUtc)
			.ToListAsync(cancellationToken);
	}

	public async Task<TenantMembership?> FindMembershipAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.TenantId == tenantId)
			.Where(membership => membership.PlatformUserId == platformUserId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<TenantMembership?> FindMembershipByIdAsync(
		Guid tenantId,
		Guid membershipId,
		CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.TenantId == tenantId)
			.Where(membership => membership.Id == membershipId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<TenantMembership>> ListMembershipsAsync(
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.TenantId == tenantId)
			.OrderBy(membership => membership.CreatedAtUtc)
			.ToListAsync(cancellationToken);
	}

	public async Task<bool> TenantCodeExistsAsync(string code, CancellationToken cancellationToken)
	{
		return await db.Tenants
			.Where(tenant => tenant.Code == code)
			.AnyAsync(cancellationToken);
	}

	public async Task<int> CountActiveTenantAdminsAsync(Guid tenantId, CancellationToken cancellationToken)
	{
		return await db.Memberships
			.Where(membership => membership.TenantId == tenantId)
			.Where(membership => membership.Role == MembershipRole.TenantAdmin)
			.Where(membership => membership.Status == MembershipStatus.Active)
			.CountAsync(cancellationToken);
	}

	public async Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		await db.SaveChangesAsync(cancellationToken);
	}
}
