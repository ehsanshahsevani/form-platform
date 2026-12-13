using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Modules.Forms.Contracts.Forms;
using FormPlatform.Modules.Forms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

public sealed class SqlServerPublicRuntimeApiTests
{
	[SqlServerFact]
	public async Task Public_runtime_persists_anonymous_submission_through_http_and_sql_server()
	{
		var serverConnection = SqlServerTestConnection.GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(serverConnection));

		var databaseName = $"FormPlatformRuntime_{Guid.NewGuid():N}";
		var connection = new SqlConnectionStringBuilder(serverConnection!)
		{
			InitialCatalog = databaseName,
			TrustServerCertificate = true
		}.ConnectionString;
		var tenantId = Guid.NewGuid();

		try
		{
			using var factory = new SqlServerRuntimeApiFactory(connection);
			using var client = factory.CreateClient();
			client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId.ToString());

			await using (var scope = factory.Services.CreateAsyncScope())
			{
				var db = scope.ServiceProvider.GetRequiredService<FormDbContext>();
				await db.Database.MigrateAsync();

				var expectedMigrations = db.Database.GetMigrations().ToArray();
				var appliedMigrations = await db.Database.GetAppliedMigrationsAsync();
				Assert.Equal(expectedMigrations, appliedMigrations);
			}

			var formResponse = await client.PostAsJsonAsync(
				"/api/v1/forms",
				new CreateFormRequest($"public-{Guid.NewGuid():N}", "Public SQL form", null));
			Assert.Equal(HttpStatusCode.Created, formResponse.StatusCode);
			var form = await formResponse.Content.ReadFromJsonAsync<FormResponse>();
			Assert.NotNull(form);

			const string schema = """
				{
				  "schemaVersion": 2,
				  "metadata": {},
				  "pages": [
				    {
				      "id": "page",
				      "title": "Public form",
				      "sections": [
				        {
				          "id": "section",
				          "title": "Details",
				          "fields": [
				            {
				              "id": "name-field",
				              "type": "standard.text",
				              "name": "name",
				              "label": "Name",
				              "configVersion": 1,
				              "config": { "required": true }
			            }
			          ]
			        }
			      ]
			    }
			  ]
			}
			""";
			var versionResponse = await client.PostAsJsonAsync(
				$"/api/v1/forms/{form.Id}/versions",
				new CreateVersionRequest(schema, "Public"));
			Assert.Equal(HttpStatusCode.Created, versionResponse.StatusCode);
			var version = await versionResponse.Content.ReadFromJsonAsync<VersionResponse>();
			Assert.NotNull(version);

			var publishResponse = await client.PostAsync(
				$"/api/v1/forms/{form.Id}/versions/{version.Id}/publish",
				null);
			Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);

			client.DefaultRequestHeaders.Remove("X-Tenant-Id");
			var runtimeRoute = $"/api/v1/public/runtime/forms/{form.Id}/versions/{version.Id}";
			var runtimeResponse = await client.GetAsync(runtimeRoute);
			Assert.Equal(HttpStatusCode.OK, runtimeResponse.StatusCode);

			using var submissionRequest = new StringContent(
				"""
				{
				  "data": { "name": "Ada" },
				  "externalSubjectId": "forged-subject",
				  "integrationId": "00000000-0000-0000-0000-000000000001",
				  "issuer": "forged-issuer"
				}
				""",
				Encoding.UTF8,
				"application/json");
			var submissionResponse = await client.PostAsync(
				$"{runtimeRoute}/submissions",
				submissionRequest);
			Assert.Equal(HttpStatusCode.Created, submissionResponse.StatusCode);
			var submission = await submissionResponse.Content.ReadFromJsonAsync<SubmissionResponse>();
			Assert.NotNull(submission);
			Assert.Equal("{\"name\":\"Ada\"}", submission.Data.GetRawText());
			Assert.Null(submission.ExternalSubjectId);
			Assert.Null(submission.IntegrationId);
			Assert.Null(submission.Issuer);

			await using var verificationScope = factory.Services.CreateAsyncScope();
			var verificationDb = verificationScope.ServiceProvider.GetRequiredService<FormDbContext>();
			var persistedSubmission = await verificationDb.Submissions
				.IgnoreQueryFilters()
				.AsNoTracking()
				.Where(item => item.Id == submission.Id)
				.SingleAsync();

			Assert.Equal(tenantId, persistedSubmission.TenantId);
			Assert.Equal(form.Id, persistedSubmission.FormId);
			Assert.Equal(version.Id, persistedSubmission.FormVersionId);
			using var persistedData = JsonDocument.Parse(persistedSubmission.DataJson);
			Assert.Equal("Ada", persistedData.RootElement.GetProperty("name").GetString());
			Assert.Null(persistedSubmission.ExternalSubjectId);
			Assert.Null(persistedSubmission.IntegrationId);
			Assert.Null(persistedSubmission.Issuer);
		}
		finally
		{
			var options = new DbContextOptionsBuilder<FormDbContext>()
				.UseSqlServer(connection)
				.Options;
			await using var cleanup = new FormDbContext(options, new TestTenantContext(tenantId));
			await cleanup.Database.EnsureDeletedAsync();
		}
	}

	private sealed class SqlServerRuntimeApiFactory(string connection) : WebApplicationFactory<Program>
	{
		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseEnvironment("Development");
			builder.UseSetting("ConnectionStrings:Forms", connection);
		}
	}

	private sealed class TestTenantContext(Guid tenantId) : ITenantContext
	{
		public Guid TenantId { get; } = tenantId;
		public Guid? UserId { get; } = null;
		public bool IsResolved { get; } = true;
		public TenantResolutionSource Source { get; } = TenantResolutionSource.AuthenticatedClaim;
	}
}
