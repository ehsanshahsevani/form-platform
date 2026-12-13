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

		Execute.Sql(
			"ALTER TABLE [Submissions] ADD CONSTRAINT [CK_Submissions_RespondentIdentity] " +
			"CHECK (([ExternalSubjectId] IS NULL AND [IntegrationId] IS NULL AND [Issuer] IS NULL) " +
			"OR ([ExternalSubjectId] IS NOT NULL AND [IntegrationId] IS NOT NULL AND [Issuer] IS NOT NULL))");
	}

	public override void Down()
	{
		Execute.Sql(
			"ALTER TABLE [Submissions] DROP CONSTRAINT [CK_Submissions_RespondentIdentity]");

		Delete.Column("ExternalSubjectId")
			.FromTable("Submissions");

		Delete.Column("IntegrationId")
			.FromTable("Submissions");

		Delete.Column("Issuer")
			.FromTable("Submissions");
	}
}
