using FormPlatform.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Identity.Infrastructure;

internal sealed class AuthenticationSessionConfiguration : IEntityTypeConfiguration<AuthenticationSessionRecord>
{
	public void Configure(EntityTypeBuilder<AuthenticationSessionRecord> builder)
	{
		builder.ToTable("AuthenticationSessions");
		builder.HasKey(session => session.Id);
		builder.Property(session => session.RefreshTokenHash).HasMaxLength(64);
		builder.HasIndex(session => session.RefreshTokenHash).IsUnique();
		builder.HasIndex(session => new { session.PlatformUserId, session.RevokedAtUtc });
		builder.HasOne<PlatformUser>()
			.WithMany()
			.HasForeignKey(session => session.PlatformUserId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
