using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.TenantManagement.Infrastructure.Persistence;

public sealed class TenantManagementDbContext(DbContextOptions<TenantManagementDbContext> options) : DbContext(options)
{
	public DbSet<Tenant> Tenants
	{
		get
		{
			return Set<Tenant>();
		}
	}

	public DbSet<TenantMembership> Memberships
	{
		get
		{
			return Set<TenantMembership>();
		}
	}

	public DbSet<PlatformRoleRecord> PlatformRoles
	{
		get
		{
			return Set<PlatformRoleRecord>();
		}
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(TenantManagementDbContext).Assembly);
	}
}
