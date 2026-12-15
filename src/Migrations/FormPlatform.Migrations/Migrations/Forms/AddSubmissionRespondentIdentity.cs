using FluentMigrator;

namespace FormPlatform.Migrations.Forms;

[Migration(20261210182603, "AddSubmissionRespondentIdentity")]
public sealed class AddSubmissionRespondentIdentity : Migration
{
	public override void Up()
	{
		Alter.Table("Submissions")
			.AddColumn("ExternalSubjectId")
			.AsString(256)
			.Nullable();

		Alter.Table("Submissions")
			.AddColumn("IntegrationId")
			.AsGuid()
			.Nullable();

		Alter.Table("Submissions")
			.AddColumn("Issuer")
			.AsString(512)
			.Nullable();

	}

	public override void Down()
	{
		Delete.Column("ExternalSubjectId")
			.FromTable("Submissions");

		Delete.Column("IntegrationId")
			.FromTable("Submissions");

		Delete.Column("Issuer")
			.FromTable("Submissions");
	}
}
