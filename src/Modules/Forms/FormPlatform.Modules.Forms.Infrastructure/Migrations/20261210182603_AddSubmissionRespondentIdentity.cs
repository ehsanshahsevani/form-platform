using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FormPlatform.Modules.Forms.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSubmissionRespondentIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalSubjectId",
                table: "Submissions",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IntegrationId",
                table: "Submissions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Issuer",
                table: "Submissions",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Submissions_RespondentIdentity",
                table: "Submissions",
                sql: "([ExternalSubjectId] IS NULL AND [IntegrationId] IS NULL AND [Issuer] IS NULL) OR ([ExternalSubjectId] IS NOT NULL AND [IntegrationId] IS NOT NULL AND [Issuer] IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Submissions_RespondentIdentity",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "ExternalSubjectId",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "IntegrationId",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "Issuer",
                table: "Submissions");
        }
    }
}
