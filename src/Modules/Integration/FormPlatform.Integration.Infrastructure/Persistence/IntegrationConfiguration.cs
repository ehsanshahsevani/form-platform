using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.Integration.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FormPlatform.Integration.Infrastructure.Persistence;

internal sealed class IntegrationConfiguration(bool isSqlServer) : IEntityTypeConfiguration<IntegrationAggregate>
{
	public void Configure(EntityTypeBuilder<IntegrationAggregate> builder)
	{
		builder.ToTable("Integrations");
		builder.HasKey(integration => integration.Id);
		builder.Property(integration => integration.Name).HasMaxLength(200).IsRequired();
		builder.Property(integration => integration.ClientIdentifier).HasMaxLength(100).IsRequired();
		builder.Property(integration => integration.NormalizedClientIdentifier).HasMaxLength(100).IsRequired();
		builder.Property(integration => integration.Status).HasConversion<string>().HasMaxLength(32);
		builder.Property(integration => integration.CreatedAtUtc).IsRequired();
		builder.Property(integration => integration.UpdatedAtUtc).IsRequired();
		builder.Ignore(integration => integration.Permissions);
		builder.Ignore(integration => integration.AllowedAudiences);
		builder.Ignore(integration => integration.AllowedClientAuthenticationMethods);
		builder.Ignore(integration => integration.TrustedIssuers);
		builder.Ignore(integration => integration.ClientSecrets);
		builder.HasIndex(integration => integration.NormalizedClientIdentifier).IsUnique();
		builder.HasIndex(integration => new { integration.TenantId, integration.Status });
		builder.OwnsMany<IntegrationClientSecretRecord>("_clientSecrets", secrets =>
		{
			secrets.ToTable("IntegrationClientSecrets");
			secrets.WithOwner().HasForeignKey(secret => secret.IntegrationId);
			secrets.HasKey(secret => secret.Id);
			secrets.Property(secret => secret.Id).ValueGeneratedNever();
			secrets.Property(secret => secret.SecretHash).HasMaxLength(64).IsRequired();
			secrets.HasIndex(secret => secret.SecretHash).IsUnique();
			secrets.HasIndex(secret => new { secret.IntegrationId, secret.RevokedAtUtc });
		});
		builder.OwnsMany<TrustedIssuerConfiguration>("_trustedIssuers", issuers =>
		{
			issuers.ToTable("IntegrationTrustedIssuers");
			issuers.WithOwner().HasForeignKey("IntegrationId");
			issuers.HasKey(issuer => issuer.TrustedProviderId);
			issuers.Property(issuer => issuer.TrustedProviderId).ValueGeneratedNever();
			issuers.Property(issuer => issuer.Issuer).HasMaxLength(500).IsRequired();
			issuers.Property(issuer => issuer.MetadataAddress).HasMaxLength(1000);
			issuers.Property(issuer => issuer.JwksUri).HasMaxLength(1000);
			issuers.Property(issuer => issuer.Status).HasConversion<string>().HasMaxLength(32);
			issuers.Ignore(issuer => issuer.Audience);
			issuers.Property(issuer => issuer.ExpectedAudiences)
				.HasConversion(new ValueConverter<IReadOnlyList<string>, string>(
					values => JsonSerializer.Serialize(values, (JsonSerializerOptions?)null),
					value => JsonSerializer.Deserialize<string[]>(value, (JsonSerializerOptions?)null) ?? Array.Empty<string>()))
				.HasColumnType(isSqlServer == true ? "nvarchar(max)" : "text");
			issuers.Property(issuer => issuer.AllowedAlgorithms)
				.HasConversion(new ValueConverter<IReadOnlyList<string>, string>(
					values => JsonSerializer.Serialize(values, (JsonSerializerOptions?)null),
					value => JsonSerializer.Deserialize<string[]>(value, (JsonSerializerOptions?)null) ?? Array.Empty<string>()))
				.HasColumnType(isSqlServer == true ? "nvarchar(max)" : "text");
			issuers.Property(issuer => issuer.TrustedSigningKeys)
				.HasConversion(new ValueConverter<IReadOnlyList<TrustedSigningKeyConfiguration>, string>(
					values => JsonSerializer.Serialize(values, (JsonSerializerOptions?)null),
					value => JsonSerializer.Deserialize<TrustedSigningKeyConfiguration[]>(value, (JsonSerializerOptions?)null) ?? Array.Empty<TrustedSigningKeyConfiguration>()))
				.HasColumnType(isSqlServer == true ? "nvarchar(max)" : "text");
		});
		builder.OwnsMany<IntegrationPermissionGrant>("_permissions", permissions =>
		{
			permissions.ToTable("IntegrationPermissions");
			permissions.HasKey(permission => new { permission.IntegrationId, permission.Permission });
		});
		builder.OwnsMany<IntegrationClientAuthenticationMethodRecord>("_clientAuthenticationMethods", methods =>
		{
			methods.ToTable("IntegrationClientAuthenticationMethods");
			methods.WithOwner().HasForeignKey(method => method.IntegrationId);
			methods.HasKey(method => new { method.IntegrationId, method.Method });
			methods.Property(method => method.Method).HasMaxLength(64);
		});
		builder.OwnsMany<IntegrationAllowedAudienceRecord>("_allowedAudiences", audiences =>
		{
			audiences.ToTable("IntegrationAllowedAudiences");
			audiences.WithOwner().HasForeignKey(audience => audience.IntegrationId);
			audiences.HasKey(audience => new { audience.IntegrationId, audience.Audience });
			audiences.Property(audience => audience.Audience).HasMaxLength(500);
		});
	}
}
