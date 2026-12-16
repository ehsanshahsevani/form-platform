using System.Text.Json;
using FormPlatform.Api.Authentication;
using FormPlatform.Api.Common;
using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Submissions;
using FormPlatform.Modules.Forms.Contracts.Forms;
using FormPlatform.TenantManagement.Contracts.Memberships;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FormPlatform.Api.Endpoints.Runtime;

internal static class RuntimeEndpoints
{
	public static IEndpointRouteBuilder MapRuntimeEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var runtime = endpoints.MapGroup("/api/v1/runtime");
		runtime.RequireRateLimiting("runtime");
		runtime.RequireAuthorization(new AuthorizeAttribute
		{
			AuthenticationSchemes = string.Join(
				",",
				JwtBearerDefaults.AuthenticationScheme,
				DirectTrustAuthenticationHandler.SchemeName)
		});
		runtime.MapGet(
			"/forms/{formId:guid}/versions/{versionId:guid}",
			GetAuthenticatedFormAsync);
		runtime.MapGet("/forms/{formId:guid}", GetLatestAuthenticatedFormAsync);
		runtime.MapGet("/forms/resolve", GetAuthenticatedFormByLocationAsync);
		runtime.MapPost(
			"/forms/{formId:guid}/versions/{versionId:guid}/submissions",
			CreateAuthenticatedSubmissionAsync);
		runtime.MapGet("/submissions/{submissionId:guid}", GetSubmissionAsync);

		var publicRuntime = endpoints.MapGroup("/api/v1/public/runtime")
			.RequireRateLimiting("runtime");
		publicRuntime.MapGet(
			"/forms/{formId:guid}/versions/{versionId:guid}",
			GetPublicFormAsync);
		publicRuntime.MapPost(
			"/forms/{formId:guid}/versions/{versionId:guid}/submissions",
			CreatePublicSubmissionAsync);

		return endpoints;
	}

	private static async Task<IResult> GetAuthenticatedFormAsync(
		Guid formId,
		Guid versionId,
		IFormsService service,
		IExternalRespondentContext respondent,
		CancellationToken cancellationToken)
	{
		if (respondent.IsAuthenticated == false || respondent.CanAccessFormRuntime == false)
		{
			return Results.Forbid();
		}

		var result = await service.GetAuthenticatedIntegrationVersionAsync(formId, versionId, cancellationToken);
		return ApiResultMapper.Map(result, version => Results.Ok(ToRuntimeForm(version)));
	}

	private static async Task<IResult> GetLatestAuthenticatedFormAsync(
		Guid formId,
		IFormsService service,
		IExternalRespondentContext respondent,
		CancellationToken cancellationToken)
	{
		if (respondent.IsAuthenticated == false || respondent.CanAccessFormRuntime == false)
		{
			return Results.Forbid();
		}

		var result = await service.GetRuntimeVersionAsync(formId, cancellationToken);
		return ApiResultMapper.Map(result, version => Results.Ok(ToRuntimeForm(version)));
	}

	private static async Task<IResult> GetAuthenticatedFormByLocationAsync(
		[FromQuery(Name = "namespace")] string namespaceKey,
		[FromQuery] string locationKey,
		IFormsService service,
		IExternalRespondentContext respondent,
		CancellationToken cancellationToken)
	{
		if (respondent.IsAuthenticated == false || respondent.CanAccessFormRuntime == false)
		{
			return Results.Forbid();
		}

		var result = await service.GetRuntimeVersionByLocationAsync(
			namespaceKey,
			locationKey,
			cancellationToken);
		return ApiResultMapper.Map(result, version => Results.Ok(ToRuntimeForm(version)));
	}

	private static async Task<IResult> GetPublicFormAsync(
		Guid formId,
		Guid versionId,
		IFormsService service,
		CancellationToken cancellationToken)
	{
		var result = await service.GetPublicVersionAsync(formId, versionId, cancellationToken);
		return ApiResultMapper.Map(result, version => Results.Ok(ToRuntimeForm(version)));
	}

	private static async Task<IResult> CreateAuthenticatedSubmissionAsync(
		Guid formId,
		Guid versionId,
		[FromBody] CreateSubmissionRequest request,
		ISubmissionManager manager,
		CancellationToken cancellationToken)
	{
		if (TryReadData(request, out var dataJson) == false)
		{
			return ApiProblemResponses.Create(
				StatusCodes.Status400BadRequest,
				"submission.data.required",
				"The request is invalid.",
				"Submission data is required.");
		}

		var result = await manager.CreateAsync(formId, versionId, dataJson, cancellationToken);
		return ApiResultMapper.Map(result, CreateSubmissionResponse);
	}

	private static async Task<IResult> CreatePublicSubmissionAsync(
		Guid formId,
		Guid versionId,
		[FromBody] CreateSubmissionRequest request,
		ISubmissionManager manager,
		CancellationToken cancellationToken)
	{
		if (TryReadData(request, out var dataJson) == false)
		{
			return ApiProblemResponses.Create(
				StatusCodes.Status400BadRequest,
				"submission.data.required",
				"The request is invalid.",
				"Submission data is required.");
		}

		var result = await manager.CreatePublicAsync(formId, versionId, dataJson, cancellationToken);
		return ApiResultMapper.Map(result, CreateSubmissionResponse);
	}

	private static async Task<IResult> GetSubmissionAsync(
		Guid submissionId,
		HttpContext httpContext,
		ITenantContext tenant,
		IExternalRespondentContext respondent,
		IManagementScopeAccessChecker accessChecker,
		ISubmissionManager manager,
		CancellationToken cancellationToken)
	{
		var canRead = respondent.IsAuthenticated == true
			? respondent.CanReadSubmissions
			: await HasTenantAdminAccessAsync(
				httpContext.User,
				tenant,
				accessChecker,
				cancellationToken);
		if (canRead == false)
		{
			return Results.Forbid();
		}

		var result = await manager.GetAsync(submissionId, cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
	}

	private static async Task<bool> HasTenantAdminAccessAsync(
		System.Security.Claims.ClaimsPrincipal principal,
		ITenantContext tenant,
		IManagementScopeAccessChecker accessChecker,
		CancellationToken cancellationToken)
	{
		var userIdValue = principal.FindFirst("sub")?.Value;
		if (Guid.TryParse(userIdValue, out var userId) == false
			|| userId == Guid.Empty
			|| tenant.IsResolved == false
			|| tenant.TenantId == Guid.Empty)
		{
			return false;
		}

		return await accessChecker.HasActiveTenantScopeAsync(
			userId,
			tenant.TenantId,
			TenantRole.TenantAdmin.ToString(),
			cancellationToken);
	}

	private static RuntimeFormResponse ToRuntimeForm(VersionResponse version)
	{
		using var document = JsonDocument.Parse(version.Schema);
		return new RuntimeFormResponse(
			version.FormId,
			version.Id,
			version.VersionNumber,
			version.SchemaVersion,
			document.RootElement.Clone());
	}

	private static bool TryReadData(CreateSubmissionRequest request, out string dataJson)
	{
		dataJson = string.Empty;
		if (request.Data.HasValue == false || request.Data.Value.ValueKind == JsonValueKind.Undefined)
		{
			return false;
		}

		dataJson = request.Data.Value.GetRawText();
		return true;
	}

	private static IResult CreateSubmissionResponse(SubmissionResponse submission)
	{
		return Results.Created($"/api/v1/runtime/submissions/{submission.Id}", submission);
	}

	private static IResult OkResponse<TResponse>(TResponse response)
	{
		return Results.Ok(response);
	}
}
