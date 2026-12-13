using System.Data;
using FluentMigrator;

namespace FormPlatform.Migrations.Identity;

[Migration(20261211095742, "InitialIdentity")]
public sealed class InitialIdentity : Migration
{
	public override void Up()
	{
		Create.Table("OtpChallenges")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("NormalizedPhoneNumber").AsString(10).NotNullable()
			.WithColumn("Purpose").AsString(32).NotNullable()
			.WithColumn("CodeHash").AsString(64).NotNullable()
			.WithColumn("Salt").AsBinary(32).NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ExpiresAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ConsumedAtUtc").AsDateTime2().Nullable()
			.WithColumn("FailedAttempts").AsInt32().NotNullable();

		Create.Table("PlatformUsers")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("PhoneNumber").AsString(10).NotNullable()
			.WithColumn("Email").AsString(320).NotNullable()
			.WithColumn("CredentialState").AsString(32).NotNullable()
			.WithColumn("Status").AsString(32).NotNullable()
			.WithColumn("EmailVerifiedAtUtc").AsDateTime2().Nullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("UpdatedAtUtc").AsDateTime2().NotNullable();

		var authenticationSessionsTable = Create.Table("AuthenticationSessions")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("PlatformUserId").AsGuid().NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ExpiresAtUtc").AsDateTime2().NotNullable()
			.WithColumn("RevokedAtUtc").AsDateTime2().Nullable()
			.WithColumn("RefreshTokenHash").AsString(64).Nullable()
			.WithColumn("RefreshTokenExpiresAtUtc").AsDateTime2().Nullable()
			.WithColumn("RefreshTokenGeneration").AsInt32().NotNullable()
			.WithColumn("ActiveTenantId").AsGuid().Nullable()
			.WithColumn("IsPlatformAdminScope").AsBoolean().NotNullable();

		if (MigrationSql.IsSqlServer == true)
		{
			authenticationSessionsTable.WithColumn("ActiveTenantRole").AsCustom("nvarchar(max)").Nullable();
		}
		else
		{
			authenticationSessionsTable.WithColumn("ActiveTenantRole").AsString().Nullable();
		}

		Create.UniqueConstraint("AK_AuthenticationSessions_Id_PlatformUserId")
			.OnTable("AuthenticationSessions")
			.Columns("Id", "PlatformUserId");

		Create.ForeignKey("FK_AuthenticationSessions_PlatformUsers_PlatformUserId")
			.FromTable("AuthenticationSessions")
			.ForeignColumn("PlatformUserId")
			.ToTable("PlatformUsers")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Table("PlatformCredentials")
			.WithColumn("PlatformUserId").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("PasswordHash").AsString(1024).NotNullable()
			.WithColumn("FailedAccessCount").AsInt32().NotNullable()
			.WithColumn("LockoutEndUtc").AsDateTime2().Nullable()
			.WithColumn("UpdatedAtUtc").AsDateTime2().NotNullable();

		Create.ForeignKey("FK_PlatformCredentials_PlatformUsers_PlatformUserId")
			.FromTable("PlatformCredentials")
			.ForeignColumn("PlatformUserId")
			.ToTable("PlatformUsers")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Table("AuthenticationRefreshTokens")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("SessionId").AsGuid().NotNullable()
			.WithColumn("TokenHash").AsString(64).NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ExpiresAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ConsumedAtUtc").AsDateTime2().Nullable()
			.WithColumn("RevokedAtUtc").AsDateTime2().Nullable();

		Create.ForeignKey("FK_AuthenticationRefreshTokens_AuthenticationSessions_SessionId")
			.FromTable("AuthenticationRefreshTokens")
			.ForeignColumn("SessionId")
			.ToTable("AuthenticationSessions")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Table("PlatformSessionTickets")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("PlatformUserId").AsGuid().NotNullable()
			.WithColumn("SessionId").AsGuid().NotNullable()
			.WithColumn("TicketHash").AsString(64).NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ExpiresAtUtc").AsDateTime2().NotNullable()
			.WithColumn("ConsumedAtUtc").AsDateTime2().Nullable();

		Create.ForeignKey("FK_PlatformSessionTickets_AuthenticationSessions_SessionId_PlatformUserId")
			.FromTable("PlatformSessionTickets")
			.ForeignColumns("SessionId", "PlatformUserId")
			.ToTable("AuthenticationSessions")
			.PrimaryColumns("Id", "PlatformUserId")
			.OnDelete(Rule.Cascade);

		Create.Index("IX_AuthenticationRefreshTokens_SessionId_ConsumedAtUtc")
			.OnTable("AuthenticationRefreshTokens")
			.OnColumn("SessionId").Ascending()
			.OnColumn("ConsumedAtUtc").Ascending();

		Create.Index("IX_AuthenticationRefreshTokens_TokenHash")
			.OnTable("AuthenticationRefreshTokens")
			.OnColumn("TokenHash").Unique();

		Create.Index("IX_AuthenticationSessions_PlatformUserId_RevokedAtUtc")
			.OnTable("AuthenticationSessions")
			.OnColumn("PlatformUserId").Ascending()
			.OnColumn("RevokedAtUtc").Ascending();

		Execute.Sql(
			$"CREATE UNIQUE INDEX {MigrationSql.Quote("IX_AuthenticationSessions_RefreshTokenHash")} " +
			$"ON {MigrationSql.Quote("AuthenticationSessions")} ({MigrationSql.Quote("RefreshTokenHash")}) " +
			$"WHERE {MigrationSql.Quote("RefreshTokenHash")} IS NOT NULL");

		Create.Index("IX_OtpChallenges_NormalizedPhoneNumber_Purpose_CreatedAtUtc")
			.OnTable("OtpChallenges")
			.OnColumn("NormalizedPhoneNumber").Ascending()
			.OnColumn("Purpose").Ascending()
			.OnColumn("CreatedAtUtc").Ascending();

		Create.Index("IX_PlatformSessionTickets_ExpiresAtUtc")
			.OnTable("PlatformSessionTickets")
			.OnColumn("ExpiresAtUtc");

		Create.Index("IX_PlatformSessionTickets_SessionId_PlatformUserId")
			.OnTable("PlatformSessionTickets")
			.OnColumn("SessionId").Ascending()
			.OnColumn("PlatformUserId").Ascending();

		Create.Index("IX_PlatformSessionTickets_TicketHash")
			.OnTable("PlatformSessionTickets")
			.OnColumn("TicketHash").Unique();

		Create.Index("IX_PlatformUsers_PhoneNumber")
			.OnTable("PlatformUsers")
			.OnColumn("PhoneNumber").Unique();
	}

	public override void Down()
	{
		Delete.Table("AuthenticationRefreshTokens");

		Delete.Table("OtpChallenges");

		Delete.Table("PlatformCredentials");

		Delete.Table("PlatformSessionTickets");

		Delete.Table("AuthenticationSessions");

		Delete.Table("PlatformUsers");
	}
}
