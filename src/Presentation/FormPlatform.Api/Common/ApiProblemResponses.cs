using FormPlatform.Application.Abstractions;

namespace FormPlatform.Api.Common;

internal static class ApiProblemResponses
{
	public static IResult FromError(Error error, int statusCode)
	{
		var code = statusCode >= StatusCodes.Status500InternalServerError
			? "internal.error"
			: error.Code;
		var detail = statusCode >= StatusCodes.Status500InternalServerError
			? "An unexpected error occurred."
			: error.Description;
		IReadOnlyList<ErrorDetail> errors = statusCode >= StatusCodes.Status500InternalServerError
			? Array.Empty<ErrorDetail>()
			: error.Details ?? Array.Empty<ErrorDetail>();

		return Create(statusCode, code, TitleFor(statusCode), detail, errors);
	}

	public static IResult Create(
		int statusCode,
		string code,
		string title,
		string? detail = null,
		IReadOnlyList<ErrorDetail>? errors = null)
	{
		var extensions = new Dictionary<string, object?>
		{
			["code"] = code,
			["errors"] = errors ?? Array.Empty<ErrorDetail>()
		};

		return Results.Problem(
			statusCode: statusCode,
			title: title,
			detail: detail,
			extensions: extensions);
	}

	public static IResult ForStatusCode(int statusCode)
	{
		return Create(statusCode, CodeFor(statusCode), TitleFor(statusCode));
	}

	public static string CodeFor(int statusCode)
	{
		return statusCode switch
		{
			StatusCodes.Status400BadRequest => "request.invalid",
			StatusCodes.Status401Unauthorized => "authentication.required",
			StatusCodes.Status403Forbidden => "authorization.denied",
			StatusCodes.Status404NotFound => "resource.not_found",
			StatusCodes.Status405MethodNotAllowed => "request.method_not_allowed",
			StatusCodes.Status409Conflict => "request.conflict",
			StatusCodes.Status415UnsupportedMediaType => "request.unsupported_media_type",
			StatusCodes.Status422UnprocessableEntity => "request.validation_failed",
			StatusCodes.Status429TooManyRequests => "request.rate_limited",
			StatusCodes.Status503ServiceUnavailable => "service.unavailable",
			_ => "internal.error"
		};
	}

	public static string TitleFor(int statusCode)
	{
		return statusCode switch
		{
			StatusCodes.Status400BadRequest => "The request is invalid.",
			StatusCodes.Status401Unauthorized => "Authentication is required.",
			StatusCodes.Status403Forbidden => "The request is not authorized.",
			StatusCodes.Status404NotFound => "The requested resource was not found.",
			StatusCodes.Status405MethodNotAllowed => "The request method is not allowed.",
			StatusCodes.Status409Conflict => "The request conflicts with the current resource state.",
			StatusCodes.Status415UnsupportedMediaType => "The request content type is not supported.",
			StatusCodes.Status422UnprocessableEntity => "The request could not be processed.",
			StatusCodes.Status429TooManyRequests => "Too many requests.",
			StatusCodes.Status503ServiceUnavailable => "The service is temporarily unavailable.",
			_ => "An unexpected error occurred."
		};
	}
}
