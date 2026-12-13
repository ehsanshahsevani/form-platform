using System.Data;
using FluentMigrator;

namespace FormPlatform.Migrations.Forms;

[Migration(20261122111702, "InitialForms")]
public sealed class InitialForms : Migration
{
	public override void Up()
	{
		var formsTable = Create.Table("Forms")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("TenantId").AsGuid().NotNullable()
			.WithColumn("Code").AsString(100).NotNullable()
			.WithColumn("Name").AsString(200).NotNullable()
			.WithColumn("Description").AsString(2000).Nullable()
			.WithColumn("Status").AsInt32().NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("UpdatedAtUtc").AsDateTime2().NotNullable();

		if (MigrationSql.IsSqlServer == true)
		{
			formsTable.WithColumn("RowVersion").AsCustom("rowversion").NotNullable();
		}

		Create.UniqueConstraint("AK_Forms_TenantId_Id")
			.OnTable("Forms")
			.Columns("TenantId", "Id");

		var formVersionsTable = Create.Table("FormVersions")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("FormId").AsGuid().NotNullable()
			.WithColumn("TenantId").AsGuid().NotNullable()
			.WithColumn("VersionNumber").AsInt32().NotNullable()
			.WithColumn("SchemaVersion").AsInt32().NotNullable()
			.WithColumn("Status").AsInt32().NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable()
			.WithColumn("PublishedAtUtc").AsDateTime2().Nullable();

		if (MigrationSql.IsSqlServer == true)
		{
			formVersionsTable.WithColumn("Schema").AsCustom("nvarchar(max)").NotNullable();
			formVersionsTable.WithColumn("RowVersion").AsCustom("rowversion").NotNullable();
		}
		else
		{
			formVersionsTable.WithColumn("Schema").AsString().NotNullable();
		}

		Create.UniqueConstraint("AK_FormVersions_TenantId_FormId_Id")
			.OnTable("FormVersions")
			.Columns("TenantId", "FormId", "Id");

		Execute.Sql(
			$"ALTER TABLE {MigrationSql.Quote("FormVersions")} ADD CONSTRAINT {MigrationSql.Quote("CK_FormVersions_PublicationState")} " +
			$"CHECK (({MigrationSql.Quote("Status")} = 0 AND {MigrationSql.Quote("PublishedAtUtc")} IS NULL) " +
			$"OR ({MigrationSql.Quote("Status")} IN (1, 2) AND {MigrationSql.Quote("PublishedAtUtc")} IS NOT NULL))");

		Create.ForeignKey("FK_FormVersions_Forms_TenantId_FormId")
			.FromTable("FormVersions")
			.ForeignColumns("TenantId", "FormId")
			.ToTable("Forms")
			.PrimaryColumns("TenantId", "Id")
			.OnDelete(Rule.Cascade);

		var submissionsTable = Create.Table("Submissions")
			.WithColumn("Id").AsGuid().PrimaryKey().NotNullable()
			.WithColumn("TenantId").AsGuid().NotNullable()
			.WithColumn("FormId").AsGuid().NotNullable()
			.WithColumn("FormVersionId").AsGuid().NotNullable()
			.WithColumn("CreatedAtUtc").AsDateTime2().NotNullable();

		if (MigrationSql.IsSqlServer == true)
		{
			submissionsTable.WithColumn("DataJson").AsCustom("nvarchar(max)").NotNullable();
		}
		else
		{
			submissionsTable.WithColumn("DataJson").AsString().NotNullable();
		}

		Create.ForeignKey("FK_Submissions_FormVersions_TenantId_FormId_FormVersionId")
			.FromTable("Submissions")
			.ForeignColumns("TenantId", "FormId", "FormVersionId")
			.ToTable("FormVersions")
			.PrimaryColumns("TenantId", "FormId", "Id")
			.OnDelete(Rule.None);

		Create.ForeignKey("FK_Submissions_Forms_TenantId_FormId")
			.FromTable("Submissions")
			.ForeignColumns("TenantId", "FormId")
			.ToTable("Forms")
			.PrimaryColumns("TenantId", "Id")
			.OnDelete(Rule.None);

		Create.Index("IX_Forms_TenantId_Code")
			.OnTable("Forms")
			.OnColumn("TenantId").Ascending()
			.OnColumn("Code").Unique();

		Create.Index("IX_FormVersions_FormId_VersionNumber")
			.OnTable("FormVersions")
			.OnColumn("FormId").Ascending()
			.OnColumn("VersionNumber").Unique();

		Create.Index("IX_Submissions_TenantId_FormId_CreatedAtUtc")
			.OnTable("Submissions")
			.OnColumn("TenantId").Ascending()
			.OnColumn("FormId").Ascending()
			.OnColumn("CreatedAtUtc").Ascending();

		Create.Index("IX_Submissions_TenantId_FormId_FormVersionId")
			.OnTable("Submissions")
			.OnColumn("TenantId").Ascending()
			.OnColumn("FormId").Ascending()
			.OnColumn("FormVersionId").Ascending();
	}

	public override void Down()
	{
		Delete.Table("Submissions");

		Delete.Table("FormVersions");

		Delete.Table("Forms");
	}
}
