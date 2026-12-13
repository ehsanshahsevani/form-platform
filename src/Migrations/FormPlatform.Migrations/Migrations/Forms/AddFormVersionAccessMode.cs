using FluentMigrator;

namespace FormPlatform.Migrations.Forms;

[Migration(20261210150248, "AddFormVersionAccessMode")]
public sealed class AddFormVersionAccessMode : Migration
{
	public override void Up()
	{
		Alter.Table("FormVersions")
			.AddColumn("AccessMode")
			.AsInt32()
			.NotNullable()
			.WithDefaultValue(2);
	}

	public override void Down()
	{
		Delete.Column("AccessMode")
			.FromTable("FormVersions");
	}
}
