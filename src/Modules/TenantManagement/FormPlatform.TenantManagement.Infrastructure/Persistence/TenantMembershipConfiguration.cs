using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.TenantManagement.Infrastructure.Persistence;

internal sealed class TenantMembershipConfiguration : IEntityTypeConfiguration<TenantMembership>
{
	public void Configure(EntityTypeBuilder<TenantMembership> builder)
	{
		builder.ToTable("TenantMemberships");
		builder.HasKey(membership => membership.Id);
		builder.Property(membership => membership.TenantId).IsRequired();
		builder.Property(membership => membership.PlatformUserId).IsRequired();
		builder.Property(membership => membership.Role).IsRequired();
		builder.Property(membership => membership.Status).IsRequired();
		builder.Property(membership => membership.CreatedAtUtc).IsRequired();
		builder.HasOne<Tenant>()
			.WithMany()
			.HasForeignKey(membership => membership.TenantId)
			.OnDelete(DeleteBehavior.Restrict);
		builder.HasIndex(membership => new { membership.TenantId, membership.PlatformUserId }).IsUnique();
		builder.HasIndex(membership => new { membership.PlatformUserId, membership.Status });
	}
}
