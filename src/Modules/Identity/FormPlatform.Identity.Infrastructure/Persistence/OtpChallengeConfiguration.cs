using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallengeRecord>
{
	public void Configure(EntityTypeBuilder<OtpChallengeRecord> builder)
	{
		builder.ToTable("OtpChallenges");
		builder.HasKey(challenge => challenge.Id);
		builder.Property(challenge => challenge.NormalizedPhoneNumber).HasMaxLength(10).IsRequired();
		builder.Property(challenge => challenge.Purpose).HasMaxLength(32).IsRequired();
		builder.Property(challenge => challenge.CodeHash).HasMaxLength(64).IsRequired();
		builder.Property(challenge => challenge.Salt).HasMaxLength(32).IsRequired();
		builder.HasIndex(challenge => new
		{
			challenge.NormalizedPhoneNumber,
			challenge.Purpose,
			challenge.CreatedAtUtc
		});
	}
}
