using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.TenantManagement.Infrastructure.Persistence;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
	public void Configure(EntityTypeBuilder<Tenant> builder)
	{
		builder.ToTable("Tenants");
		builder.HasKey(tenant => tenant.Id);
		builder.Property(tenant => tenant.Code).HasMaxLength(64).IsRequired();
		builder.Property(tenant => tenant.Name).HasMaxLength(200).IsRequired();
		builder.Property(tenant => tenant.Status).IsRequired();
		builder.Property(tenant => tenant.CreatedAtUtc).IsRequired();
		builder.HasIndex(tenant => tenant.Code).IsUnique();
	}
}
