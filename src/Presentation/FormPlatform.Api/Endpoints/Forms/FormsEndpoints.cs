using FormPlatform.Api.Common;
using FormPlatform.Api.Extensions;
using FormPlatform.Application.Abstractions;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Submissions;
using FormPlatform.Modules.Forms.Contracts.Forms;
using Microsoft.AspNetCore.Mvc;

namespace FormPlatform.Api.Endpoints.Forms;

internal static class FormsEndpoints
{
	public static IEndpointRouteBuilder MapFormsEndpoints(
		this IEndpointRouteBuilder endpoints,
		IHostEnvironment environment)
	{
		var forms = endpoints.MapTenantGroup("/api/v1/forms");

		forms.AddEndpointFilter(TenantAdminEndpointFilter.InvokeAsync);

		if (environment.IsDevelopment() == false)
		{
			forms.RequireAuthorization("management");
		}

		forms.MapPost("", CreateFormAsync);
		forms.MapGet("", ListFormsAsync);
		forms.MapGet("/{formId:guid}", GetFormAsync);
		forms.MapGet("/{formId:guid}/versions/{versionId:guid}", GetVersionAsync);
		forms.MapPost("/{formId:guid}/versions", CreateVersionAsync);
		forms.MapPut("/{formId:guid}/versions/{versionId:guid}", UpdateVersionAsync);
		forms.MapPost("/{formId:guid}/versions/{versionId:guid}/publish", PublishVersionAsync);
		forms.MapGet("/{formId:guid}/submissions", ListSubmissionsAsync);

		return endpoints;
	}

	private static async Task<IResult> CreateFormAsync(
		[FromBody] CreateFormRequest request,
		IFormsService service,
		CancellationToken cancellationToken)
	{
		Result<FormResponse> result = await service.CreateAsync(request, cancellationToken);
		return ApiResultMapper.Map(result, CreateFormResponse);
	}

	private static async Task<IResult> ListFormsAsync(
		IFormsService service,
		CancellationToken cancellationToken)
	{
		var result = await service.ListAsync(cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
	}

	private static async Task<IResult> GetFormAsync(
		Guid formId,
		IFormsService service,
		CancellationToken cancellationToken)
	{
		var result = await service.GetAsync(formId, cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
	}

	private static async Task<IResult> GetVersionAsync(
		Guid formId,
		Guid versionId,
		IFormsService service,
		CancellationToken cancellationToken)
	{
		var result = await service.GetVersionAsync(formId, versionId, cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
	}

	private static async Task<IResult> CreateVersionAsync(
		Guid formId,
		[FromBody] CreateVersionRequest request,
		IFormsService service,
		CancellationToken cancellationToken)
	{
		var result = await service.CreateVersionAsync(
			formId,
			request.Schema,
			request.AccessMode,
			cancellationToken);
		return ApiResultMapper.Map(result, CreateVersionResponse);
	}

	private static async Task<IResult> PublishVersionAsync(
		Guid formId,
		Guid versionId,
		IFormsService service,
		CancellationToken cancellationToken)
	{
		var result = await service.PublishAsync(formId, versionId, cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
	}

	private static async Task<IResult> UpdateVersionAsync(
		Guid formId,
		Guid versionId,
		[FromBody] UpdateVersionRequest request,
		IFormsService service,
		CancellationToken cancellationToken)
	{
		var result = await service.UpdateVersionAsync(formId, versionId, request.Schema, cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
	}

	private static async Task<IResult> ListSubmissionsAsync(
		Guid formId,
		ISubmissionManager manager,
		CancellationToken cancellationToken)
	{
		var result = await manager.ListByFormAsync(formId, cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
	}

	private static IResult CreateFormResponse(FormResponse form)
	{
		return Results.Created($"/api/v1/forms/{form.Id}", form);
	}

	private static IResult CreateVersionResponse(VersionResponse version)
	{
		return Results.Created($"/api/v1/forms/{version.FormId}/versions/{version.Id}", version);
	}

	private static IResult OkResponse<TResponse>(TResponse response)
	{
		return Results.Ok(response);
	}
}
