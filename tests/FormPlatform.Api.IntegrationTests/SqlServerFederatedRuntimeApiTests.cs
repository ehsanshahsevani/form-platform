using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Migrations;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Infrastructure.Persistence;
using FormPlatform.Modules.Forms.Contracts.Forms;
using FormPlatform.Modules.Forms.Infrastructure.Persistence;
using FormPlatform.TenantManagement.Domain.Tenants;
using FormPlatform.TenantManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

public sealed class SqlServerFederatedRuntimeApiTests
{
	private const string RuntimeAudience = "FormPlatform.Runtime";
	private const string SubjectIssuer = "https://issuer.example.test";
	private const string SubjectAudience = RuntimeAudience;
	private const string ClientIdentifier = "forms-e2e-client";

	[SqlServerFact]
	public async Task Token_exchange_and_authenticated_runtime_use_sql_persisted_configuration()
	{
		var serverConnection = SqlServerTestConnection.GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(serverConnection));

		var formsConnection = CreateDatabaseConnection(serverConnection!, "FormPlatformFederatedForms");
		var integrationConnection = CreateDatabaseConnection(serverConnection!, "FormPlatformFederatedIntegrations");
		var tenantConnection = CreateDatabaseConnection(serverConnection!, "FormPlatformFederatedTenants");
		var tenantId = Guid.NewGuid();

		using var subjectSigningKey = RSA.Create(2048);
		var subjectKeyId = $"test-key-{Guid.NewGuid():N}";

		try
		{
			using var factory = new SqlServerFederatedRuntimeApiFactory(
				formsConnection,
				integrationConnection,
				tenantConnection);
			using var client = factory.CreateClient();

			Guid integrationId;
			IntegrationCredentialIssue credential;
			await using (var scope = factory.Services.CreateAsyncScope())
			{
				var tenantDb = scope.ServiceProvider.GetRequiredService<TenantManagementDbContext>();
				await SqlServerTestConnection.CreateEmptyDatabaseAsync(formsConnection);
				DatabaseMigrator.MigrateUp(
					formsConnection,
					"FormPlatform.Migrations.Forms",
					DatabaseProvider.SqlServer);
				await SqlServerTestConnection.CreateEmptyDatabaseAsync(integrationConnection);
				DatabaseMigrator.MigrateUp(
					integrationConnection,
					"FormPlatform.Migrations.Integration",
					DatabaseProvider.SqlServer);
				await SqlServerTestConnection.CreateEmptyDatabaseAsync(tenantConnection);
				DatabaseMigrator.MigrateUp(
					tenantConnection,
					"FormPlatform.Migrations.TenantManagement",
					DatabaseProvider.SqlServer);

				var tenant = Tenant.Create(
					$"federated-{Guid.NewGuid():N}",
					"Federated Runtime Test",
					DateTime.UtcNow);
				tenantDb.Tenants.Add(tenant);
				await tenantDb.SaveChangesAsync();
				tenantId = tenant.Id;

				var registration = scope.ServiceProvider
					.GetRequiredService<IIntegrationRegistrationService>();
				var registeredIntegration = await registration.RegisterAsync(
					tenantId,
					new CreateIntegrationRequest(
						"Federated Runtime Test",
						ClientIdentifier,
					[
							IntegrationPermissionCodes.FormRuntimeAccess,
							IntegrationPermissionCodes.SubmissionCreate
						],
						[RuntimeAudience]),
					CancellationToken.None);
				Assert.True(registeredIntegration.IsSuccess);
				integrationId = registeredIntegration.Value.IntegrationId;

				var credentials = scope.ServiceProvider
					.GetRequiredService<IIntegrationCredentialIssuer>();
				credential = await credentials.IssueInitialSecretAsync(
					integrationId,
					CancellationToken.None);

				var management = scope.ServiceProvider
					.GetRequiredService<IIntegrationManagementService>();
				var trustedIssuer = await management.RegisterTrustedIssuerAsync(
					tenantId,
					integrationId,
					new RegisterTrustedIssuerRequest(
						SubjectIssuer,
						[SubjectAudience],
						["RS256"],
						[
							new TrustedSigningKeyDto(
								subjectKeyId,
								"RS256",
								subjectSigningKey.ExportSubjectPublicKeyInfoPem())
						]),
					CancellationToken.None);
				Assert.True(trustedIssuer.IsSuccess);

				var enabled = await management.SetTokenExchangeStatusAsync(
					tenantId,
					integrationId,
					true,
					CancellationToken.None);
				Assert.True(enabled.IsSuccess);

				var directTrustEnabled = await management.SetDirectTrustStatusAsync(
					tenantId,
					integrationId,
					true,
					CancellationToken.None);
				Assert.True(directTrustEnabled.IsSuccess);
			}

			var nowUtc = DateTime.UtcNow;
			var subjectToken = CreateSubjectToken(subjectSigningKey, subjectKeyId, nowUtc);
			var encodedClientIdentifier = Uri.EscapeDataString(ClientIdentifier);
			var encodedClientSecret = Uri.EscapeDataString(credential.ClientSecret);
			var basicCredentials = Convert.ToBase64String(
				Encoding.UTF8.GetBytes($"{encodedClientIdentifier}:{encodedClientSecret}"));
			using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "/connect/token");
			tokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicCredentials);
			tokenRequest.Content = new FormUrlEncodedContent(
				new Dictionary<string, string>
				{
					["grant_type"] = OAuthTokenExchangeValues.GrantType,
					["subject_token"] = subjectToken,
					["subject_token_type"] = OAuthTokenExchangeValues.AccessTokenType,
					["requested_token_type"] = OAuthTokenExchangeValues.AccessTokenType,
					["audience"] = RuntimeAudience,
					["scope"] = string.Join(
						' ',
						IntegrationPermissionCodes.FormRuntimeAccess,
						IntegrationPermissionCodes.SubmissionCreate)
				});
			var tokenResponse = await client.SendAsync(tokenRequest);
			Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
			var tokenSet = await tokenResponse.Content.ReadFromJsonAsync<OAuthTokenExchangeResponse>();
			Assert.NotNull(tokenSet);
			Assert.Equal("Bearer", tokenSet.TokenType);
			Assert.Equal(RuntimeAudience, ReadAudience(tokenSet.AccessToken));

			client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId.ToString());
			var formResponse = await client.PostAsJsonAsync(
				"/api/v1/forms",
				new CreateFormRequest($"federated-{Guid.NewGuid():N}", "Authenticated form", null));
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
				      "title": "Authenticated form",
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
				new CreateVersionRequest(schema, "AuthenticatedIntegration"));
			Assert.Equal(HttpStatusCode.Created, versionResponse.StatusCode);
			var version = await versionResponse.Content.ReadFromJsonAsync<VersionResponse>();
			Assert.NotNull(version);

			var publishResponse = await client.PostAsync(
				$"/api/v1/forms/{form.Id}/versions/{version.Id}/publish",
				null);
			Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
			client.DefaultRequestHeaders.Remove("X-Tenant-Id");
			client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenSet.AccessToken);

			var runtimeRoute = $"/api/v1/runtime/forms/{form.Id}/versions/{version.Id}";
			var runtimeForm = await client.GetAsync(runtimeRoute);
			Assert.Equal(HttpStatusCode.OK, runtimeForm.StatusCode);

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
			Assert.Equal("respondent-42", submission.ExternalSubjectId);
			Assert.Equal(integrationId, submission.IntegrationId);
			Assert.Equal(SubjectIssuer, submission.Issuer);

			await using var verificationScope = factory.Services.CreateAsyncScope();
			var verificationDb = verificationScope.ServiceProvider.GetRequiredService<FormDbContext>();
			var persistedSubmission = await verificationDb.Submissions
				.IgnoreQueryFilters()
				.AsNoTracking()
				.Where(item => item.Id == submission.Id)
				.SingleAsync();
			Assert.Equal(tenantId, persistedSubmission.TenantId);
			Assert.Equal("respondent-42", persistedSubmission.ExternalSubjectId);
			Assert.Equal(integrationId, persistedSubmission.IntegrationId);
			Assert.Equal(SubjectIssuer, persistedSubmission.Issuer);

				var directTrustAuthenticator = verificationScope.ServiceProvider
					.GetRequiredService<IDirectTrustAuthenticator>();
				var integrationRepository = verificationScope.ServiceProvider
					.GetRequiredService<IIntegrationRepository>();
				var persistedIntegration = await integrationRepository.FindByIdAsync(
					integrationId,
					CancellationToken.None);
				Assert.NotNull(persistedIntegration);
				var integrationPermissions = persistedIntegration.Permissions
					.Select(permission => permission.ToString())
					.ToHashSet(StringComparer.Ordinal);
				var directTrustResult = await directTrustAuthenticator.ResolveAsync(
					new AuthenticatedIntegrationClient(
						integrationId,
						tenantId,
						integrationPermissions),
					subjectToken,
					RuntimeAudience,
					IntegrationPermissionCodes.FormRuntimeAccess,
					CancellationToken.None);
				Assert.True(
					directTrustResult.Status == ExternalAssertionValidationStatus.Valid,
					$"Direct Trust validation failed: {directTrustResult.Status}");

			using var directTrustReadRequest = new HttpRequestMessage(HttpMethod.Get, runtimeRoute);
			directTrustReadRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", subjectToken);
			directTrustReadRequest.Headers.Add("X-Integration-Id", integrationId.ToString());
			directTrustReadRequest.Headers.Add("X-Integration-Audience", RuntimeAudience);
			using var directTrustRead = await client.SendAsync(directTrustReadRequest);
			Assert.Equal(HttpStatusCode.OK, directTrustRead.StatusCode);

			using var directTrustSubmissionRequest = new HttpRequestMessage(
				HttpMethod.Post,
				$"{runtimeRoute}/submissions");
			directTrustSubmissionRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", subjectToken);
			directTrustSubmissionRequest.Headers.Add("X-Integration-Id", integrationId.ToString());
			directTrustSubmissionRequest.Headers.Add("X-Integration-Audience", RuntimeAudience);
			directTrustSubmissionRequest.Content = new StringContent(
				"""
				{
				  "data": { "name": "Grace" },
				  "externalSubjectId": "forged-subject",
				  "integrationId": "00000000-0000-0000-0000-000000000001",
				  "issuer": "forged-issuer"
				}
				""",
				Encoding.UTF8,
				"application/json");
			using var directTrustSubmissionResponse = await client.SendAsync(directTrustSubmissionRequest);
			Assert.Equal(HttpStatusCode.Created, directTrustSubmissionResponse.StatusCode);
			var directTrustSubmission = await directTrustSubmissionResponse.Content
				.ReadFromJsonAsync<SubmissionResponse>();
			Assert.NotNull(directTrustSubmission);
			Assert.Equal("respondent-42", directTrustSubmission.ExternalSubjectId);
			Assert.Equal(integrationId, directTrustSubmission.IntegrationId);
			Assert.Equal(SubjectIssuer, directTrustSubmission.Issuer);

			using var invalidAudienceRequest = new HttpRequestMessage(HttpMethod.Get, runtimeRoute);
			invalidAudienceRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", subjectToken);
			invalidAudienceRequest.Headers.Add("X-Integration-Id", integrationId.ToString());
			invalidAudienceRequest.Headers.Add("X-Integration-Audience", "https://invalid.example.test");
			using var invalidAudienceResponse = await client.SendAsync(invalidAudienceRequest);
			Assert.Equal(HttpStatusCode.Unauthorized, invalidAudienceResponse.StatusCode);

			using var foreignIntegrationRequest = new HttpRequestMessage(HttpMethod.Get, runtimeRoute);
			foreignIntegrationRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", subjectToken);
			foreignIntegrationRequest.Headers.Add("X-Integration-Id", Guid.NewGuid().ToString());
			foreignIntegrationRequest.Headers.Add("X-Integration-Audience", RuntimeAudience);
			using var foreignIntegrationResponse = await client.SendAsync(foreignIntegrationRequest);
			Assert.Equal(HttpStatusCode.Unauthorized, foreignIntegrationResponse.StatusCode);

			using var invalidTokenRequest = new HttpRequestMessage(HttpMethod.Get, runtimeRoute);
			invalidTokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");
			invalidTokenRequest.Headers.Add("X-Integration-Id", integrationId.ToString());
			invalidTokenRequest.Headers.Add("X-Integration-Audience", RuntimeAudience);
			using var invalidTokenResponse = await client.SendAsync(invalidTokenRequest);
			Assert.Equal(HttpStatusCode.Unauthorized, invalidTokenResponse.StatusCode);
		}
		finally
		{
			var formsOptions = new DbContextOptionsBuilder<FormDbContext>()
				.UseSqlServer(formsConnection)
				.Options;
			await using (var cleanup = new FormDbContext(
				formsOptions,
				new CleanupTenantContext(tenantId)))
			{
				await cleanup.Database.EnsureDeletedAsync();
			}

			var integrationOptions = new DbContextOptionsBuilder<IntegrationDbContext>()
				.UseSqlServer(integrationConnection)
				.Options;
			await using (var cleanup = new IntegrationDbContext(integrationOptions))
			{
				await cleanup.Database.EnsureDeletedAsync();
			}

			var tenantOptions = new DbContextOptionsBuilder<TenantManagementDbContext>()
				.UseSqlServer(tenantConnection)
				.Options;
			await using (var cleanup = new TenantManagementDbContext(tenantOptions))
			{
				await cleanup.Database.EnsureDeletedAsync();
			}
		}
	}

	private static string CreateDatabaseConnection(string serverConnection, string databasePrefix)
	{
		var databaseName = $"{databasePrefix}_{Guid.NewGuid():N}";
		return new SqlConnectionStringBuilder(serverConnection)
		{
			InitialCatalog = databaseName,
			TrustServerCertificate = true
		}.ConnectionString;
	}

	private static string CreateSubjectToken(RSA signingKey, string keyId, DateTime nowUtc)
	{
		var securityKey = new RsaSecurityKey(signingKey)
		{
			KeyId = keyId
		};
		var tokenDescriptor = new SecurityTokenDescriptor
		{
			Issuer = SubjectIssuer,
			Audience = SubjectAudience,
			TokenType = "at+jwt",
			IssuedAt = nowUtc,
			NotBefore = nowUtc.AddMinutes(-1),
			Expires = nowUtc.AddMinutes(5),
			Claims = new Dictionary<string, object>
			{
				["sub"] = "respondent-42",
				["token_purpose"] = "external_respondent",
				["client_id"] = "partner-frontend",
				["jti"] = Guid.NewGuid().ToString("N"),
				["scope"] = string.Join(
					' ',
					IntegrationPermissionCodes.FormRuntimeAccess,
					IntegrationPermissionCodes.SubmissionCreate)
			},
			SigningCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.RsaSha256)
		};

		return new JsonWebTokenHandler().CreateToken(tokenDescriptor);
	}

	private static string ReadAudience(string token)
	{
		var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
		return parsed.Audiences.Single();
	}

	private sealed class CleanupTenantContext(Guid tenantId) : ITenantContext
	{
		public Guid TenantId { get; } = tenantId;
		public Guid? UserId { get; } = null;
		public bool IsResolved { get; } = true;
		public TenantResolutionSource Source { get; } = TenantResolutionSource.AuthenticatedClaim;
	}

	private sealed class SqlServerFederatedRuntimeApiFactory(
		string formsConnection,
		string integrationConnection,
		string tenantConnection) : WebApplicationFactory<Program>
	{
		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseEnvironment("Development");
			builder.UseSetting("ConnectionStrings:Forms", formsConnection);
			builder.UseSetting("Database:Provider", "SqlServer");
			builder.UseSetting("ConnectionStrings:Integration", integrationConnection);
			builder.UseSetting("ConnectionStrings:TenantManagement", tenantConnection);
			builder.UseSetting("Authentication:Jwt:Issuer", "https://form-platform.example.test");
			builder.UseSetting("Authentication:Jwt:ManagementAudience", "FormPlatform.Management");
			builder.UseSetting("Authentication:Jwt:RuntimeAudiences:0", RuntimeAudience);
		}
	}
}
