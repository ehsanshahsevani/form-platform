using FormPlatform.Api;
using FormPlatform.Modules.Forms.Application;
using FormPlatform.Modules.Forms.Contracts;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace FormPlatform.Api.Endpoints;

internal static class RuntimeEndpoints
{
	public static IEndpointRouteBuilder MapRuntimeEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var runtime = endpoints.MapTenantGroup("/api/v1/runtime");
		runtime.MapPost(
			"/forms/{formId:guid}/versions/{versionId:guid}/submissions",
			CreateSubmissionAsync);
		runtime.MapGet("/submissions/{submissionId:guid}", GetSubmissionAsync);

		return endpoints;
	}

	private static async Task<IResult> CreateSubmissionAsync(
		Guid formId,
		Guid versionId,
		[FromBody] CreateSubmissionRequest request,
		ISubmissionManager manager,
		CancellationToken cancellationToken)
	{
		if (request.Data.HasValue == false || request.Data.Value.ValueKind == JsonValueKind.Undefined)
		{
			return Results.Problem(
				statusCode: StatusCodes.Status400BadRequest,
				title: "Submission data is required.");
		}

		var result = await manager.CreateAsync(
			formId,
			versionId,
			request.Data.Value.GetRawText(),
			cancellationToken);
		return ApiResultMapper.Map(result, CreateSubmissionResponse);
	}

	private static async Task<IResult> GetSubmissionAsync(
		Guid submissionId,
		ISubmissionManager manager,
		CancellationToken cancellationToken)
	{
		var result = await manager.GetAsync(submissionId, cancellationToken);
		return ApiResultMapper.Map(result, OkResponse);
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
