using System.Data;
using FluentMigrator;

namespace FormPlatform.Migrations.Integration;

[Migration(20261210101129, "InitialIntegration")]
public sealed class InitialIntegration : Migration
{
	public override void Up()
	{
		Create.Table("Integrations")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("TenantId").AsGuid().NotNullable()
			.WithColumn("Name").AsString(200).NotNullable()
			.WithColumn("ClientIdentifier").AsString(100).NotNullable()
			.WithColumn("NormalizedClientIdentifier").AsString(100).NotNullable()
			.WithColumn("Status").AsString(32).NotNullable()
			.WithColumn("TokenExchangeEnabled").AsBoolean().NotNullable()
			.WithColumn("DirectTrustEnabled").AsBoolean().NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("UpdatedAtUtc").AsDateTime2().NotNullable();

		Create.Table("IntegrationAllowedAudiences")
			.WithColumn("IntegrationId").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("Audience").AsString(500).PrimaryKey().NotNullable();

		Create.ForeignKey("FK_IntegrationAllowedAudiences_Integrations_IntegrationId")
			.FromTable("IntegrationAllowedAudiences")
			.ForeignColumn("IntegrationId")
			.ToTable("Integrations")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Table("IntegrationClientAuthenticationMethods")
			.WithColumn("IntegrationId").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("Method").AsString(64).PrimaryKey().NotNullable();

		Create.ForeignKey("FK_IntegrationClientAuthenticationMethods_Integrations_IntegrationId")
			.FromTable("IntegrationClientAuthenticationMethods")
			.ForeignColumn("IntegrationId")
			.ToTable("Integrations")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Table("IntegrationClientSecrets")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("IntegrationId").AsGuid().NotNullable()
			.WithColumn("SecretHash").AsString(64).NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ExpiresAtUtc").AsDateTime2().Nullable()
			.WithColumn("RevokedAtUtc").AsDateTime2().Nullable();

		Create.ForeignKey("FK_IntegrationClientSecrets_Integrations_IntegrationId")
			.FromTable("IntegrationClientSecrets")
			.ForeignColumn("IntegrationId")
			.ToTable("Integrations")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Table("IntegrationPermissions")
			.WithColumn("IntegrationId").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("Permission").AsInt32().PrimaryKey().NotNullable();

		Create.ForeignKey("FK_IntegrationPermissions_Integrations_IntegrationId")
			.FromTable("IntegrationPermissions")
			.ForeignColumn("IntegrationId")
			.ToTable("Integrations")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		var trustedIssuersTable = Create.Table("IntegrationTrustedIssuers")
			.WithColumn("TrustedProviderId").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("Issuer").AsString(500).NotNullable()
			.WithColumn("MetadataAddress").AsString(1000).Nullable()
			.WithColumn("JwksUri").AsString(1000).Nullable()
			.WithColumn("Status").AsString(32).NotNullable()
			.WithColumn("UpdatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("IntegrationId").AsGuid().NotNullable();

		if (MigrationSql.IsSqlServer == true)
		{
			trustedIssuersTable.WithColumn("ExpectedAudiences").AsCustom("nvarchar(max)").NotNullable();
			trustedIssuersTable.WithColumn("AllowedAlgorithms").AsCustom("nvarchar(max)").NotNullable();
			trustedIssuersTable.WithColumn("TrustedSigningKeys").AsCustom("nvarchar(max)").NotNullable();
		}
		else
		{
			trustedIssuersTable.WithColumn("ExpectedAudiences").AsString().NotNullable();
			trustedIssuersTable.WithColumn("AllowedAlgorithms").AsString().NotNullable();
			trustedIssuersTable.WithColumn("TrustedSigningKeys").AsString().NotNullable();
		}

		Create.ForeignKey("FK_IntegrationTrustedIssuers_Integrations_IntegrationId")
			.FromTable("IntegrationTrustedIssuers")
			.ForeignColumn("IntegrationId")
			.ToTable("Integrations")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Index("IX_IntegrationClientSecrets_IntegrationId_RevokedAtUtc")
			.OnTable("IntegrationClientSecrets")
			.OnColumn("IntegrationId").Ascending()
			.OnColumn("RevokedAtUtc").Ascending();

		Create.Index("IX_IntegrationClientSecrets_SecretHash")
			.OnTable("IntegrationClientSecrets")
			.OnColumn("SecretHash").Unique();

		Create.Index("IX_Integrations_NormalizedClientIdentifier")
			.OnTable("Integrations")
			.OnColumn("NormalizedClientIdentifier").Unique();

		Create.Index("IX_Integrations_TenantId_Status")
			.OnTable("Integrations")
			.OnColumn("TenantId").Ascending()
			.OnColumn("Status").Ascending();

		Create.Index("IX_IntegrationTrustedIssuers_IntegrationId")
			.OnTable("IntegrationTrustedIssuers")
			.OnColumn("IntegrationId");
	}

	public override void Down()
	{
		Delete.Table("IntegrationAllowedAudiences");

		Delete.Table("IntegrationClientAuthenticationMethods");

		Delete.Table("IntegrationClientSecrets");

		Delete.Table("IntegrationPermissions");

		Delete.Table("IntegrationTrustedIssuers");

		Delete.Table("Integrations");
	}
}
