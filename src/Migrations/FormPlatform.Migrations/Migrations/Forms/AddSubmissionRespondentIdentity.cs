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
			$"ALTER TABLE {MigrationSql.Quote("Submissions")} ADD CONSTRAINT {MigrationSql.Quote("CK_Submissions_RespondentIdentity")} " +
			$"CHECK (({MigrationSql.Quote("ExternalSubjectId")} IS NULL AND {MigrationSql.Quote("IntegrationId")} IS NULL AND {MigrationSql.Quote("Issuer")} IS NULL) " +
			$"OR ({MigrationSql.Quote("ExternalSubjectId")} IS NOT NULL AND {MigrationSql.Quote("IntegrationId")} IS NOT NULL AND {MigrationSql.Quote("Issuer")} IS NOT NULL))");
	}

	public override void Down()
	{
		Execute.Sql(
			$"ALTER TABLE {MigrationSql.Quote("Submissions")} DROP CONSTRAINT {MigrationSql.Quote("CK_Submissions_RespondentIdentity")}");

		Delete.Column("ExternalSubjectId")
			.FromTable("Submissions");

		Delete.Column("IntegrationId")
			.FromTable("Submissions");

		Delete.Column("Issuer")
			.FromTable("Submissions");
	}
}
