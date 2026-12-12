using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FormPlatform.Integration.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Integrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ClientIdentifier = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedClientIdentifier = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TokenExchangeEnabled = table.Column<bool>(type: "bit", nullable: false),
                    DirectTrustEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Integrations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationAllowedAudiences",
                columns: table => new
                {
                    IntegrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Audience = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationAllowedAudiences", x => new { x.IntegrationId, x.Audience });
                    table.ForeignKey(
                        name: "FK_IntegrationAllowedAudiences_Integrations_IntegrationId",
                        column: x => x.IntegrationId,
                        principalTable: "Integrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationClientAuthenticationMethods",
                columns: table => new
                {
                    IntegrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationClientAuthenticationMethods", x => new { x.IntegrationId, x.Method });
                    table.ForeignKey(
                        name: "FK_IntegrationClientAuthenticationMethods_Integrations_IntegrationId",
                        column: x => x.IntegrationId,
                        principalTable: "Integrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationClientSecrets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IntegrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SecretHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationClientSecrets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IntegrationClientSecrets_Integrations_IntegrationId",
                        column: x => x.IntegrationId,
                        principalTable: "Integrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationPermissions",
                columns: table => new
                {
                    IntegrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Permission = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationPermissions", x => new { x.IntegrationId, x.Permission });
                    table.ForeignKey(
                        name: "FK_IntegrationPermissions_Integrations_IntegrationId",
                        column: x => x.IntegrationId,
                        principalTable: "Integrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationTrustedIssuers",
                columns: table => new
                {
                    TrustedProviderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Issuer = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ExpectedAudiences = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MetadataAddress = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    JwksUri = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AllowedAlgorithms = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TrustedSigningKeys = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IntegrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationTrustedIssuers", x => x.TrustedProviderId);
                    table.ForeignKey(
                        name: "FK_IntegrationTrustedIssuers_Integrations_IntegrationId",
                        column: x => x.IntegrationId,
                        principalTable: "Integrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationClientSecrets_IntegrationId_RevokedAtUtc",
                table: "IntegrationClientSecrets",
                columns: new[] { "IntegrationId", "RevokedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationClientSecrets_SecretHash",
                table: "IntegrationClientSecrets",
                column: "SecretHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Integrations_NormalizedClientIdentifier",
                table: "Integrations",
                column: "NormalizedClientIdentifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Integrations_TenantId_Status",
                table: "Integrations",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationTrustedIssuers_IntegrationId",
                table: "IntegrationTrustedIssuers",
                column: "IntegrationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IntegrationAllowedAudiences");

            migrationBuilder.DropTable(
                name: "IntegrationClientAuthenticationMethods");

            migrationBuilder.DropTable(
                name: "IntegrationClientSecrets");

            migrationBuilder.DropTable(
                name: "IntegrationPermissions");

            migrationBuilder.DropTable(
                name: "IntegrationTrustedIssuers");

            migrationBuilder.DropTable(
                name: "Integrations");
        }
    }
}
