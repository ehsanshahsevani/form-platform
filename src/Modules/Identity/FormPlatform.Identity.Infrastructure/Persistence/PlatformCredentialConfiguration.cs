using FormPlatform.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class PlatformCredentialConfiguration : IEntityTypeConfiguration<PlatformCredentialRecord>
{
	public void Configure(EntityTypeBuilder<PlatformCredentialRecord> builder)
	{
		builder.ToTable("PlatformCredentials");
		builder.HasKey(credential => credential.PlatformUserId);
		builder.Property(credential => credential.PasswordHash).HasMaxLength(1024).IsRequired();
		builder.HasOne<PlatformUser>()
			.WithOne()
			.HasForeignKey<PlatformCredentialRecord>(credential => credential.PlatformUserId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
