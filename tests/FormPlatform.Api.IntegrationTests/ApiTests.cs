using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts;
using FormPlatform.Modules.Forms.Application;
using FormPlatform.Modules.Forms.Contracts;
using FormPlatform.Modules.Forms.Contracts.Errors;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

public sealed class ApiTests : IClassFixture<ApiFactory>
{
	private readonly HttpClient _client;
	private readonly ApiFactory _factory;

	public ApiTests(ApiFactory factory)
	{
		_factory = factory;
		_client = factory.CreateClient();
	}

	[Fact]
	public async Task Health_endpoint_works()
	{
		var ct = CancellationToken.None;
		var response = await _client.GetAsync("/health", ct);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public async Task Api_rejects_missing_tenant()
	{
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");

		var response = await _client.GetAsync("/api/v1/forms", CancellationToken.None);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	[Fact]
	public async Task Swagger_document_is_available()
	{
		var ct = CancellationToken.None;
		var response = await _client.GetAsync("/swagger/v1/swagger.json", ct);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		using var swagger = await JsonDocument.ParseAsync(
			await response.Content.ReadAsStreamAsync(ct),
			cancellationToken: ct);
		var paths = swagger.RootElement.GetProperty("paths");
		var publicRuntime = paths
			.GetProperty("/api/v1/public/runtime/forms/{formId}/versions/{versionId}")
			.GetProperty("get");
		var authenticatedRuntime = paths
			.GetProperty("/api/v1/runtime/forms/{formId}/versions/{versionId}")
			.GetProperty("get");

		Assert.False(publicRuntime.TryGetProperty("security", out _));
		Assert.True(authenticatedRuntime.TryGetProperty("security", out _));
		var parameters = authenticatedRuntime.GetProperty("parameters")
			.EnumerateArray()
			.Select(parameter => parameter.GetProperty("name").GetString())
			.ToArray();
		Assert.Contains("X-Integration-Id", parameters);
		Assert.Contains("X-Integration-Audience", parameters);
	}

	[Fact]
	public async Task Runtime_token_cannot_access_management_endpoints()
	{
		var nowUtc = DateTime.UtcNow;
		var signer = _factory.Services.GetRequiredService<IJwtAccessTokenSigner>();
		var claims = new Claim[]
		{
			new("sub", Guid.NewGuid().ToString()),
			new("tenant_id", Guid.NewGuid().ToString()),
			new("integration_id", Guid.NewGuid().ToString()),
			new("token_purpose", "external_respondent")
		};
		var accessToken = await signer.IssueRuntimeTokenAsync(
			new JwtAccessTokenRequest(
				"FormPlatform.Runtime",
				claims,
				nowUtc,
				nowUtc.AddMinutes(5)),
			CancellationToken.None);
		using var currentUserRequest = new HttpRequestMessage(
			HttpMethod.Get,
			"/api/v1/identity/me");
		currentUserRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
		using var platformTenantsRequest = new HttpRequestMessage(
			HttpMethod.Get,
			"/api/v1/platform/tenants");
		platformTenantsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
		using var currentUser = await _client.SendAsync(currentUserRequest, CancellationToken.None);
		using var platformTenants = await _client.SendAsync(platformTenantsRequest, CancellationToken.None);

		Assert.Equal(HttpStatusCode.Forbidden, currentUser.StatusCode);
		Assert.Equal(HttpStatusCode.Forbidden, platformTenants.StatusCode);
	}

	[Fact]
	public async Task Cors_allows_any_origin_when_allowed_origins_is_empty()
	{
		using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/forms");
		request.Headers.Add("Origin", "http://localhost:5173");
		request.Headers.Add("Access-Control-Request-Method", "GET");
		request.Headers.Add("Access-Control-Request-Headers", "x-tenant-id,content-type");

		var response = await _client.SendAsync(request, CancellationToken.None);

		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
		Assert.Equal("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
		Assert.Contains("GET", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
		Assert.Contains("x-tenant-id", response.Headers.GetValues("Access-Control-Allow-Headers").Single());
	}

	[Fact]
	public async Task Form_version_publish_and_tenant_isolation_work()
	{
		var ct = CancellationToken.None;
		var a = Guid.NewGuid();
		var b = Guid.NewGuid();
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", a.ToString());

		var response = await _client.PostAsJsonAsync(
			"/api/v1/forms",
			new CreateFormRequest("contact", "Contact", null),
			ct);
		Assert.Equal(HttpStatusCode.Created, response.StatusCode);

		var form = await response.Content.ReadFromJsonAsync<FormResponse>(cancellationToken: ct);
		Assert.NotNull(form);
		Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/v1/forms/{form.Id}", ct)).StatusCode);

		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", b.ToString());
		Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/forms/{form.Id}", ct)).StatusCode);
		Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/v1/forms", ct)).StatusCode);
		var crossTenantDraft = await _client.PostAsJsonAsync(
			$"/api/v1/forms/{form.Id}/versions",
			new CreateVersionRequest(null),
			ct);
		Assert.Equal(HttpStatusCode.NotFound, crossTenantDraft.StatusCode);
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", a.ToString());
		const string validStructuredSchema = """
			{
			  "schemaVersion": 2,
			  "metadata": {},
			  "pages": [
			    {
			      "id": "page",
			      "title": "Page",
			      "sections": [
			        {
			          "id": "section",
			          "title": "Section",
			          "fields": [
			            {
			              "id": "field",
			              "type": "standard.text",
			              "name": "name",
			              "label": "Name",
			              "configVersion": 1,
			              "config": {}
			            }
			          ]
			        }
			      ]
			    }
			  ]
			}
			""";
		var created = await _client.PostAsJsonAsync(
			$"/api/v1/forms/{form.Id}/versions",
			new CreateVersionRequest(validStructuredSchema),
			ct);
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);

		var ver = await created.Content.ReadFromJsonAsync<VersionResponse>(cancellationToken: ct);
		Assert.NotNull(ver);
		var publishResponse = await _client.PostAsync(
			$"/api/v1/forms/{form.Id}/versions/{ver.Id}/publish",
			null,
			ct);
		Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", b.ToString());
		var crossTenantPublish = await _client.PostAsync(
			$"/api/v1/forms/{form.Id}/versions/{ver.Id}/publish",
			null,
			ct);
		Assert.Equal(HttpStatusCode.NotFound, crossTenantPublish.StatusCode);
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
	}

	[Fact]
	public async Task Field_type_catalog_is_public_and_invalid_schema_returns_structured_errors()
	{
		var ct = CancellationToken.None;
		var catalog = await _client.GetFromJsonAsync<FieldTypeResponse[]>("/api/v1/field-types", ct);
		Assert.NotNull(catalog);
		Assert.Contains(catalog, field => field.Code == "standard.text");
		Assert.Contains(catalog, field => field.Code == "standard.number");

		var tenant = Guid.NewGuid();
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());
		var formResponse = await _client.PostAsJsonAsync(
			"/api/v1/forms",
			new CreateFormRequest($"invalid-{Guid.NewGuid():N}", "Invalid schema", null),
			ct);
		var form = await formResponse.Content.ReadFromJsonAsync<FormResponse>(cancellationToken: ct);
		Assert.NotNull(form);
		const string invalidSchema = """
			{
			  "schemaVersion": 2,
			  "metadata": {},
			  "pages": [
			    {
			      "id": "page",
			      "title": "Page",
			      "sections": [
			        {
			          "id": "section",
			          "title": "Section",
			          "fields": [
			            {
			              "id": "field",
			              "type": "standard.text",
			              "name": "name",
			              "label": "Name",
			              "configVersion": 1,
			              "config": { "unknown": true }
			            }
			          ]
			        }
			      ]
			    }
			  ]
			}
			""";
		var response = await _client.PostAsJsonAsync(
			$"/api/v1/forms/{form.Id}/versions",
			new CreateVersionRequest(invalidSchema),
			ct);
		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
		Assert.True(problem.RootElement.TryGetProperty("errors", out var errors));
		Assert.Contains(
			errors.EnumerateArray(),
			error => error.GetProperty("code").GetString() == "field.config.property.unknown");

		var emptyDraft = await _client.PostAsJsonAsync(
			$"/api/v1/forms/{form.Id}/versions",
			new CreateVersionRequest(null),
			ct);
		var emptyVersion = await emptyDraft.Content.ReadFromJsonAsync<VersionResponse>(cancellationToken: ct);
		Assert.NotNull(emptyVersion);
		var publishEmpty = await _client.PostAsync($"/api/v1/forms/{form.Id}/versions/{emptyVersion.Id}/publish", null, ct);
		Assert.Equal(HttpStatusCode.BadRequest, publishEmpty.StatusCode);
		using var emptyProblem = JsonDocument.Parse(await publishEmpty.Content.ReadAsStringAsync(ct));
		Assert.Contains(
			emptyProblem.RootElement.GetProperty("errors").EnumerateArray(),
			error => error.GetProperty("code").GetString() == "schema.publish.fields.required");
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
	}

	[Fact]
	public async Task Legacy_schema_is_read_and_published_without_rewriting_persisted_content()
	{
		var ct = CancellationToken.None;
		var tenant = Guid.NewGuid();
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());
		var formResponse = await _client.PostAsJsonAsync(
			"/api/v1/forms",
			new CreateFormRequest($"legacy-{Guid.NewGuid():N}", "Legacy form", null),
			ct);
		var form = await formResponse.Content.ReadFromJsonAsync<FormResponse>(cancellationToken: ct);
		Assert.NotNull(form);

		const string legacySchema = """
			{
			  "metadata": { "title": "Old form" },
			  "fields": [
			    {
			      "id": "old-name",
			      "type": "text",
			      "name": "fullName",
			      "configuration": { "required": true }
			    }
			  ]
			}
			""";
		var created = await _client.PostAsJsonAsync(
			$"/api/v1/forms/{form.Id}/versions",
			new CreateVersionRequest(legacySchema),
			ct);
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		var draft = await created.Content.ReadFromJsonAsync<VersionResponse>(cancellationToken: ct);
		Assert.NotNull(draft);
		Assert.Equal(1, draft.SchemaVersion);
		Assert.Equal(legacySchema, draft.Schema);

		var read = await _client.GetFromJsonAsync<VersionResponse>($"/api/v1/forms/{form.Id}/versions/{draft.Id}", ct);
		Assert.NotNull(read);
		Assert.Equal(legacySchema, read.Schema);
		var publishResponse = await _client.PostAsync(
			$"/api/v1/forms/{form.Id}/versions/{draft.Id}/publish",
			null,
			ct);
		Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
		var published = await _client.GetFromJsonAsync<VersionResponse>($"/api/v1/forms/{form.Id}/versions/{draft.Id}", ct);
		Assert.NotNull(published);
		Assert.Equal(1, published.SchemaVersion);
		Assert.Equal(legacySchema, published.Schema);
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", Guid.NewGuid().ToString());
		var crossTenantRead = await _client.GetAsync(
			$"/api/v1/forms/{form.Id}/versions/{draft.Id}",
			ct);
		Assert.Equal(HttpStatusCode.NotFound, crossTenantRead.StatusCode);
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
	}

	[Fact]
	public async Task Public_runtime_allows_anonymous_reads_and_submissions_without_accepting_identity_from_request()
	{
		var ct = CancellationToken.None;
		var tenantId = Guid.NewGuid();
		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId.ToString());

		var formResponse = await _client.PostAsJsonAsync(
			"/api/v1/forms",
			new CreateFormRequest($"public-{Guid.NewGuid():N}", "Public form", null),
			ct);
		Assert.Equal(HttpStatusCode.Created, formResponse.StatusCode);
		var form = await formResponse.Content.ReadFromJsonAsync<FormResponse>(cancellationToken: ct);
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
		var versionResponse = await _client.PostAsJsonAsync(
			$"/api/v1/forms/{form.Id}/versions",
			new CreateVersionRequest(schema, "Public"),
			ct);
		Assert.Equal(HttpStatusCode.Created, versionResponse.StatusCode);
		var version = await versionResponse.Content.ReadFromJsonAsync<VersionResponse>(cancellationToken: ct);
		Assert.NotNull(version);
		var publishResponse = await _client.PostAsync(
			$"/api/v1/forms/{form.Id}/versions/{version.Id}/publish",
			null,
			ct);
		Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);

		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
		var runtimeFormRoute = $"/api/v1/public/runtime/forms/{form.Id}/versions/{version.Id}";
		var runtimeResponse = await _client.GetAsync(runtimeFormRoute, ct);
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
			System.Text.Encoding.UTF8,
			"application/json");
		var submissionResponse = await _client.PostAsync(
			$"/api/v1/public/runtime/forms/{form.Id}/versions/{version.Id}/submissions",
			submissionRequest,
			ct);
		Assert.Equal(HttpStatusCode.Created, submissionResponse.StatusCode);
		var submission = await submissionResponse.Content.ReadFromJsonAsync<SubmissionResponse>(
			cancellationToken: ct);
		Assert.NotNull(submission);
		Assert.Equal("{\"name\":\"Ada\"}", submission.Data.GetRawText());
		Assert.Null(submission.ExternalSubjectId);
		Assert.Null(submission.IntegrationId);
		Assert.Null(submission.Issuer);
	}

	[Fact]
	public async Task Submissions_require_a_published_version_round_trip_data_and_respect_tenant_scope()
	{
		var ct = CancellationToken.None;
		var tenantA = Guid.NewGuid();
		var tenantB = Guid.NewGuid();
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantA.ToString());
		var formResponse = await _client.PostAsJsonAsync(
			"/api/v1/forms",
			new CreateFormRequest($"submission-{Guid.NewGuid():N}", "Submission test", null),
			ct);
		Assert.Equal(HttpStatusCode.Created, formResponse.StatusCode);
		var form = await formResponse.Content.ReadFromJsonAsync<FormResponse>(cancellationToken: ct);
		Assert.NotNull(form);

		const string schema = """
			{
			  "schemaVersion": 2,
			  "metadata": {},
			  "pages": [
			    {
			      "id": "contact-page",
			      "title": "Contact",
			      "sections": [
			        {
			          "id": "contact-section",
			          "title": "Contact details",
			          "fields": [
			            {
			              "id": "full-name",
			              "type": "standard.text",
			              "name": "fullName",
			              "label": "Full name",
			              "configVersion": 1,
			              "config": { "required": true, "minLength": 2, "maxLength": 40 }
			            },
			            {
			              "id": "age",
			              "type": "standard.number",
			              "name": "age",
			              "label": "Age",
			              "configVersion": 1,
			              "config": { "required": true, "min": 18, "max": 120, "integerOnly": true }
			            },
			            {
			              "id": "nickname",
			              "type": "standard.text",
			              "name": "nickname",
			              "label": "Nickname",
			              "configVersion": 1,
			              "config": {}
			            }
			          ]
			        }
			      ]
			    }
			  ]
			}
			""";
		var versionResponse = await _client.PostAsJsonAsync(
			$"/api/v1/forms/{form.Id}/versions",
			new CreateVersionRequest(schema, "Public"),
			ct);
		Assert.Equal(HttpStatusCode.Created, versionResponse.StatusCode);
		var version = await versionResponse.Content.ReadFromJsonAsync<VersionResponse>(cancellationToken: ct);
		Assert.NotNull(version);
		var submissionRoute = $"/api/v1/public/runtime/forms/{form.Id}/versions/{version.Id}/submissions";
		var runtimeFormRoute = $"/api/v1/public/runtime/forms/{form.Id}/versions/{version.Id}";

		var draftRuntimeForm = await _client.GetAsync(runtimeFormRoute, ct);
		Assert.Equal(HttpStatusCode.NotFound, draftRuntimeForm.StatusCode);

		var draftSubmission = await _client.PostAsJsonAsync(
			submissionRoute,
			new { data = new { name = "Draft attempt" } },
			ct);
		Assert.Equal(HttpStatusCode.NotFound, draftSubmission.StatusCode);

		var publishResponse = await _client.PostAsync(
			$"/api/v1/forms/{form.Id}/versions/{version.Id}/publish",
			null,
			ct);
		Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
		var runtimeForm = await _client.GetFromJsonAsync<RuntimeFormResponse>(runtimeFormRoute, ct);
		Assert.NotNull(runtimeForm);
		Assert.Equal(form.Id, runtimeForm.FormId);
		Assert.Equal(version.Id, runtimeForm.VersionId);
		Assert.Equal("2", runtimeForm.Schema.GetProperty("schemaVersion").GetRawText());
		Assert.True(runtimeForm.Schema.GetProperty("pages").GetArrayLength() > 0);

		var missingRequiredField = await _client.PostAsJsonAsync(
			submissionRoute,
			new { data = new { age = 35 } },
			ct);
		Assert.Equal(HttpStatusCode.BadRequest, missingRequiredField.StatusCode);
		using (var missingErrors = await JsonDocument.ParseAsync(await missingRequiredField.Content.ReadAsStreamAsync(ct), cancellationToken: ct))
		{
			Assert.Contains(
				missingErrors.RootElement.GetProperty("errors").EnumerateArray(),
				error => error.GetProperty("code").GetString() == SubmissionErrorCodes.FieldRequired && error.GetProperty("path").GetString() == "data.fullName");
		}

		var invalidFieldValues = await _client.PostAsJsonAsync(
			submissionRoute,
			new { data = new { fullName = "A", age = 17.5 } },
			ct);
		Assert.Equal(HttpStatusCode.BadRequest, invalidFieldValues.StatusCode);
		using (var fieldErrors = await JsonDocument.ParseAsync(await invalidFieldValues.Content.ReadAsStreamAsync(ct), cancellationToken: ct))
		{
			var errors = fieldErrors.RootElement.GetProperty("errors").EnumerateArray().ToArray();
			Assert.Contains(errors, error => error.GetProperty("code").GetString() == SubmissionErrorCodes.FieldValueTooShort);
			Assert.Contains(errors, error => error.GetProperty("code").GetString() == SubmissionErrorCodes.FieldValueOutOfRange);
			Assert.Contains(errors, error => error.GetProperty("code").GetString() == SubmissionErrorCodes.FieldIntegerRequired);
		}

		var unknownField = await _client.PostAsJsonAsync(
			submissionRoute,
			new { data = new { fullName = "Ada", age = 35, unexpected = true } },
			ct);
		Assert.Equal(HttpStatusCode.BadRequest, unknownField.StatusCode);
		using (var unknownErrors = await JsonDocument.ParseAsync(await unknownField.Content.ReadAsStreamAsync(ct), cancellationToken: ct))
		{
			Assert.Contains(
				unknownErrors.RootElement.GetProperty("errors").EnumerateArray(),
				error => error.GetProperty("code").GetString() == SubmissionErrorCodes.DataPropertyUnknown && error.GetProperty("path").GetString() == "data.unexpected");
		}

		var invalidFieldType = await _client.PostAsJsonAsync(
			submissionRoute,
			new { data = new { fullName = 42, age = 35 } },
			ct);
		Assert.Equal(HttpStatusCode.BadRequest, invalidFieldType.StatusCode);
		using (var typeErrors = await JsonDocument.ParseAsync(await invalidFieldType.Content.ReadAsStreamAsync(ct), cancellationToken: ct))
		{
			Assert.Contains(
				typeErrors.RootElement.GetProperty("errors").EnumerateArray(),
				error => error.GetProperty("code").GetString() == SubmissionErrorCodes.FieldTypeInvalid && error.GetProperty("path").GetString() == "data.fullName");
		}

		var duplicateField = await _client.PostAsync(
			submissionRoute,
			new StringContent(
				"{\"data\":{\"fullName\":\"Ada\",\"age\":35,\"nickname\":\"A\",\"nickname\":\"L\"}}",
				System.Text.Encoding.UTF8,
				"application/json"),
			ct);
		Assert.Equal(HttpStatusCode.BadRequest, duplicateField.StatusCode);
		using (var duplicateErrors = await JsonDocument.ParseAsync(await duplicateField.Content.ReadAsStreamAsync(ct), cancellationToken: ct))
		{
			Assert.Contains(
				duplicateErrors.RootElement.GetProperty("errors").EnumerateArray(),
				error => error.GetProperty("code").GetString() == SubmissionErrorCodes.DataPropertyDuplicate && error.GetProperty("path").GetString() == "data.nickname");
		}

		var nonObjectData = await _client.PostAsJsonAsync(
			submissionRoute,
			new { data = new[] { "Ada", "35" } },
			ct);
		Assert.Equal(HttpStatusCode.BadRequest, nonObjectData.StatusCode);

		var created = await _client.PostAsJsonAsync(
			submissionRoute,
			new { data = new { fullName = "Ada Lovelace", age = 35, nickname = (string?)null } },
			ct);
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		var submission = await created.Content.ReadFromJsonAsync<SubmissionResponse>(cancellationToken: ct);
		Assert.NotNull(submission);
		Assert.Equal("{\"fullName\":\"Ada Lovelace\",\"age\":35,\"nickname\":null}", submission.Data.GetRawText());

		var anonymousSubmissionRead = await _client.GetAsync(
			$"/api/v1/runtime/submissions/{submission.Id}",
			ct);
		Assert.Equal(HttpStatusCode.Unauthorized, anonymousSubmissionRead.StatusCode);
		var submissionsStream = await _client.GetStreamAsync(
			$"/api/v1/forms/{form.Id}/submissions",
			ct);
		using var listed = await JsonDocument.ParseAsync(
			submissionsStream,
			cancellationToken: ct);
		Assert.Equal(1, listed.RootElement.GetArrayLength());

		_client.DefaultRequestHeaders.Remove("X-Tenant-Id");
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantB.ToString());
		var crossTenantSubmission = await _client.GetAsync(
			$"/api/v1/runtime/submissions/{submission.Id}",
			ct);
		Assert.Equal(HttpStatusCode.Unauthorized, crossTenantSubmission.StatusCode);
		var crossTenantRuntimeForm = await _client.GetAsync(runtimeFormRoute, ct);
		Assert.Equal(HttpStatusCode.OK, crossTenantRuntimeForm.StatusCode);

		var crossTenantList = await _client.GetAsync(
			$"/api/v1/forms/{form.Id}/submissions",
			ct);
		Assert.Equal(HttpStatusCode.NotFound, crossTenantList.StatusCode);
	}
}
