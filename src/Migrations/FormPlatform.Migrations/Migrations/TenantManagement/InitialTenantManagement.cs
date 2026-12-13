using System.Data;
using FluentMigrator;

namespace FormPlatform.Migrations.TenantManagement;

[Migration(20261210094755, "InitialTenantManagement")]
public sealed class InitialTenantManagement : Migration
{
	public override void Up()
	{
		Create.Table("PlatformRoles")
			.WithColumn("PlatformUserId").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("Role").AsInt32().PrimaryKey().NotNullable();

		Create.Table("Tenants")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("Code").AsString(64).NotNullable()
			.WithColumn("Name").AsString(200).NotNullable()
			.WithColumn("Status").AsInt32().NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable();

		Create.Table("TenantMemberships")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("TenantId").AsGuid().NotNullable()
			.WithColumn("PlatformUserId").AsGuid().NotNullable()
			.WithColumn("Status").AsInt32().NotNullable()
			.WithColumn("Role").AsInt32().NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable();

		Create.ForeignKey("FK_TenantMemberships_Tenants_TenantId")
			.FromTable("TenantMemberships")
			.ForeignColumn("TenantId")
			.ToTable("Tenants")
			.PrimaryColumn("Id")
			.OnDelete(Rule.None);

		Create.Index("IX_TenantMemberships_PlatformUserId_Status")
			.OnTable("TenantMemberships")
			.OnColumn("PlatformUserId").Ascending()
			.OnColumn("Status").Ascending();

		Create.Index("IX_TenantMemberships_TenantId_PlatformUserId")
			.OnTable("TenantMemberships")
			.OnColumn("TenantId").Ascending()
			.OnColumn("PlatformUserId").Unique();

		Create.Index("IX_Tenants_Code")
			.OnTable("Tenants")
			.OnColumn("Code").Unique();
	}

	public override void Down()
	{
		Delete.Table("PlatformRoles");

		Delete.Table("TenantMemberships");

		Delete.Table("Tenants");
	}
}
