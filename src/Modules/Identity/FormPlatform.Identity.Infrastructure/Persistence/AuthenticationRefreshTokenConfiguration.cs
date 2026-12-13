using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class AuthenticationRefreshTokenConfiguration
	: IEntityTypeConfiguration<AuthenticationRefreshTokenRecord>
{
	public void Configure(EntityTypeBuilder<AuthenticationRefreshTokenRecord> builder)
	{
		builder.ToTable("AuthenticationRefreshTokens");
		builder.HasKey(token => token.Id);
		builder.Property(token => token.TokenHash)
			.HasMaxLength(64)
			.IsRequired();
		builder.HasIndex(token => token.TokenHash)
			.IsUnique();
		builder.HasIndex(token => new { token.SessionId, token.ConsumedAtUtc });
		builder.HasOne<AuthenticationSessionRecord>()
			.WithMany()
			.HasForeignKey(token => token.SessionId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
