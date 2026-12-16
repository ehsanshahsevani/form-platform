using System.Data;
using FluentMigrator;

namespace FormPlatform.Migrations.Identity;

[Migration(20261216124500, "AddExternalPlatformIdentities")]
public sealed class AddExternalPlatformIdentities : Migration
{
	public override void Up()
	{
		Create.Table("ExternalPlatformIdentities")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("Issuer").AsString(200).NotNullable()
			.WithColumn("Subject").AsString(200).NotNullable()
			.WithColumn("PlatformUserId").AsGuid().NotNullable()
			.WithColumn("LinkedAtUtc").AsDateTime2().NotNullable();

		Create.ForeignKey("FK_ExternalPlatformIdentities_PlatformUsers_PlatformUserId")
			.FromTable("ExternalPlatformIdentities")
			.ForeignColumn("PlatformUserId")
			.ToTable("PlatformUsers")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.Index("IX_ExternalPlatformIdentities_Issuer_Subject")
			.OnTable("ExternalPlatformIdentities")
			.OnColumn("Issuer").Ascending()
			.OnColumn("Subject").Ascending()
			.WithOptions().Unique();

		Create.Index("IX_ExternalPlatformIdentities_PlatformUserId")
			.OnTable("ExternalPlatformIdentities")
			.OnColumn("PlatformUserId");
	}

	public override void Down()
	{
		Delete.Table("ExternalPlatformIdentities");
	}
}
