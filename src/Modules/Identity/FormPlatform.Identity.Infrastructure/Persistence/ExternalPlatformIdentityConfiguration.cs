using FormPlatform.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class ExternalPlatformIdentityConfiguration : IEntityTypeConfiguration<ExternalPlatformIdentityRecord>
{
	public void Configure(EntityTypeBuilder<ExternalPlatformIdentityRecord> builder)
	{
		builder.ToTable("ExternalPlatformIdentities");
		builder.HasKey(identity => identity.Id);
		builder.Property(identity => identity.Issuer).HasMaxLength(200).IsRequired();
		builder.Property(identity => identity.Subject).HasMaxLength(200).IsRequired();
		builder.Property(identity => identity.PlatformUserId).IsRequired();
		builder.Property(identity => identity.LinkedAtUtc).IsRequired();
		builder.HasOne<PlatformUser>()
			.WithMany()
			.HasForeignKey(identity => identity.PlatformUserId)
			.OnDelete(DeleteBehavior.Cascade);
		builder.HasIndex(identity => new { identity.Issuer, identity.Subject }).IsUnique();
		builder.HasIndex(identity => identity.PlatformUserId);
	}
}
