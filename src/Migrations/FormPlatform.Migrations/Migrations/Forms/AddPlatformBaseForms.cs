using System.Data;
using FluentMigrator;

namespace FormPlatform.Migrations.Forms;

[Migration(20261215140000, "AddPlatformBaseForms")]
public sealed class AddPlatformBaseForms : Migration
{
	public override void Up()
	{
		Delete.ForeignKey("FK_FormVersions_Forms_TenantId_FormId")
			.OnTable("FormVersions");

		Delete.ForeignKey("FK_Submissions_FormVersions_TenantId_FormId_FormVersionId")
			.OnTable("Submissions");

		Delete.ForeignKey("FK_Submissions_Forms_TenantId_FormId")
			.OnTable("Submissions");

		Delete.UniqueConstraint("AK_FormVersions_TenantId_FormId_Id")
			.FromTable("FormVersions");

		Delete.UniqueConstraint("AK_Forms_TenantId_Id")
			.FromTable("Forms");

		Delete.Index("IX_Forms_TenantId_Code")
			.OnTable("Forms");

		Alter.Table("Forms")
			.AlterColumn("TenantId")
			.AsGuid()
			.Nullable();

		Alter.Table("FormVersions")
			.AlterColumn("TenantId")
			.AsGuid()
			.Nullable();

		Alter.Table("Forms")
			.AddColumn("Namespace")
			.AsString(100)
			.Nullable();

		Alter.Table("Forms")
			.AddColumn("LocationKey")
			.AsString(200)
			.Nullable();

		Alter.Table("Forms")
			.AddColumn("BaseFormId")
			.AsGuid()
			.Nullable();

		Alter.Table("Forms")
			.AddColumn("BaseFormVersionId")
			.AsGuid()
			.Nullable();

		Create.UniqueConstraint("AK_FormVersions_FormId_Id")
			.OnTable("FormVersions")
			.Columns("FormId", "Id");

		Create.ForeignKey("FK_FormVersions_Forms_FormId")
			.FromTable("FormVersions")
			.ForeignColumn("FormId")
			.ToTable("Forms")
			.PrimaryColumn("Id")
			.OnDelete(Rule.Cascade);

		Create.ForeignKey("FK_Forms_BaseFormId_BaseFormVersionId")
			.FromTable("Forms")
			.ForeignColumns("BaseFormId", "BaseFormVersionId")
			.ToTable("FormVersions")
			.PrimaryColumns("FormId", "Id")
			.OnDelete(Rule.None);

		Create.ForeignKey("FK_Submissions_FormVersions_FormId_FormVersionId")
			.FromTable("Submissions")
			.ForeignColumns("FormId", "FormVersionId")
			.ToTable("FormVersions")
			.PrimaryColumns("FormId", "Id")
			.OnDelete(Rule.None);

		Create.Index("IX_Forms_TenantId_Code")
			.OnTable("Forms")
			.OnColumn("TenantId").Ascending()
			.OnColumn("Code").Ascending()
			.WithOptions().Unique();

		Create.Index("IX_Forms_TenantId_Namespace_LocationKey")
			.OnTable("Forms")
			.OnColumn("TenantId").Ascending()
			.OnColumn("Namespace").Ascending()
			.OnColumn("LocationKey").Ascending()
			.WithOptions().Unique();
	}

	public override void Down()
	{
		Delete.Index("IX_Forms_TenantId_Namespace_LocationKey")
			.OnTable("Forms");

		Delete.Index("IX_Forms_TenantId_Code")
			.OnTable("Forms");

		Delete.ForeignKey("FK_Submissions_FormVersions_FormId_FormVersionId")
			.OnTable("Submissions");

		Delete.ForeignKey("FK_Forms_BaseFormId_BaseFormVersionId")
			.OnTable("Forms");

		Delete.ForeignKey("FK_FormVersions_Forms_FormId")
			.OnTable("FormVersions");

		Delete.UniqueConstraint("AK_FormVersions_FormId_Id")
			.FromTable("FormVersions");

		Delete.Column("BaseFormVersionId")
			.FromTable("Forms");

		Delete.Column("BaseFormId")
			.FromTable("Forms");

		Delete.Column("LocationKey")
			.FromTable("Forms");

		Delete.Column("Namespace")
			.FromTable("Forms");

		Alter.Table("FormVersions")
			.AlterColumn("TenantId")
			.AsGuid()
			.NotNullable();

		Alter.Table("Forms")
			.AlterColumn("TenantId")
			.AsGuid()
			.NotNullable();

		Create.UniqueConstraint("AK_Forms_TenantId_Id")
			.OnTable("Forms")
			.Columns("TenantId", "Id");

		Create.UniqueConstraint("AK_FormVersions_TenantId_FormId_Id")
			.OnTable("FormVersions")
			.Columns("TenantId", "FormId", "Id");

		Create.ForeignKey("FK_FormVersions_Forms_TenantId_FormId")
			.FromTable("FormVersions")
			.ForeignColumns("TenantId", "FormId")
			.ToTable("Forms")
			.PrimaryColumns("TenantId", "Id")
			.OnDelete(Rule.Cascade);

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
			.OnColumn("Code").Ascending()
			.WithOptions().Unique();
	}
}
