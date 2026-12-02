using FormPlatform.Modules.Forms.Contracts.Errors;
using FormPlatform.Application.Abstractions;

namespace FormPlatform.Api;

internal static class ApiResultMapper
{
    public static IResult Map<T>(Result<T> result, Func<T, IResult> success)
    {
        if (result.IsSuccess)
        {
            return success(result.Value);
        }

        if (result.Error is not { } error)
        {
            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "An unexpected error occurred.");
        }

        var statusCode = StatusCodes.Status500InternalServerError;
        switch (error.Code)
        {
            case FormErrorCodes.NotFound:
            case SubmissionErrorCodes.NotFound:
                statusCode = StatusCodes.Status404NotFound;
                break;
            case FormErrorCodes.InvalidTransition:
            case FormErrorCodes.ConcurrencyConflict:
            case FormErrorCodes.Conflict:
            case SubmissionErrorCodes.VersionNotPublished:
                statusCode = StatusCodes.Status409Conflict;
                break;
            case TenantErrorCodes.Required:
            case FormErrorCodes.Invalid:
            case FormErrorCodes.InvalidSchema:
            case SubmissionErrorCodes.InvalidData:
                statusCode = StatusCodes.Status400BadRequest;
                break;
        }

        var title = "An unexpected error occurred.";
        switch (statusCode)
        {
            case StatusCodes.Status400BadRequest:
                title = "The request is invalid.";
                break;
            case StatusCodes.Status404NotFound:
                title = "The requested resource was not found.";
                break;
            case StatusCodes.Status409Conflict:
                title = "The request conflicts with the current resource state.";
                break;
        }

        var extensions = new Dictionary<string, object?>();
        if (error.Details is { Count: > 0 })
        {
            extensions["errors"] = error.Details;
        }

        return Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: statusCode == StatusCodes.Status500InternalServerError ? null : error.Description,
            extensions: extensions);
    }
}
