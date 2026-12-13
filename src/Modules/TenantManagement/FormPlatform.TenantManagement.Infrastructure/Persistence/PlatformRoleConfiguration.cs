using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.TenantManagement.Infrastructure.Persistence;

internal sealed class PlatformRoleConfiguration : IEntityTypeConfiguration<PlatformRoleRecord>
{
	public void Configure(EntityTypeBuilder<PlatformRoleRecord> builder)
	{
		builder.ToTable("PlatformRoles");
		builder.HasKey(role => new { role.PlatformUserId, role.Role });
		builder.Property(role => role.PlatformUserId).IsRequired();
		builder.Property(role => role.Role).IsRequired();
	}
}
