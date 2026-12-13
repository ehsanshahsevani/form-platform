using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Common;
using FormPlatform.TenantManagement.Contracts.Common;

namespace FormPlatform.Api.Common;

internal static class IdentityResultMapper
{
	public static IResult Map(Result result)
	{
		if (result.IsSuccess == true)
		{
			return Results.NoContent();
		}

		return MapError(result.Error);
	}

	public static IResult Map<TValue>(Result<TValue> result)
	{
		if (result.IsSuccess == true)
		{
			return Results.Ok(result.Value);
		}

		return MapError(result.Error);
	}

	private static IResult MapError(Error? error)
	{
		if (error is null)
		{
			return Results.Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "An unexpected error occurred.");
		}

		var statusCode = error.Code switch
		{
			TenantManagementErrorCodes.NotFound => StatusCodes.Status404NotFound,
			TenantManagementErrorCodes.UserNotFound => StatusCodes.Status404NotFound,
			TenantManagementErrorCodes.MembershipConflict => StatusCodes.Status409Conflict,
			TenantManagementErrorCodes.TenantCodeConflict => StatusCodes.Status409Conflict,
			TenantManagementErrorCodes.MembershipTransitionConflict => StatusCodes.Status409Conflict,
			TenantManagementErrorCodes.LastTenantAdminRequired => StatusCodes.Status409Conflict,
			TenantManagementErrorCodes.MembershipRequired => StatusCodes.Status403Forbidden,
			TenantManagementErrorCodes.MembershipInactive => StatusCodes.Status403Forbidden,
			TenantManagementErrorCodes.TenantUnavailable => StatusCodes.Status403Forbidden,
			TenantManagementErrorCodes.PlatformRoleRequired => StatusCodes.Status403Forbidden,
			TenantManagementErrorCodes.PlatformAdminRequired => StatusCodes.Status403Forbidden,
			TenantManagementErrorCodes.TenantAdminRequired => StatusCodes.Status403Forbidden,
			IdentityErrorCodes.InvalidCredentials => StatusCodes.Status401Unauthorized,
			IdentityErrorCodes.InvalidRefreshToken => StatusCodes.Status401Unauthorized,
			IdentityErrorCodes.RefreshTokenReuseDetected => StatusCodes.Status401Unauthorized,
			IdentityErrorCodes.PlatformUserDisabled => StatusCodes.Status401Unauthorized,
			IdentityErrorCodes.AccountLocked => StatusCodes.Status429TooManyRequests,
			IdentityErrorCodes.OtpRateLimited => StatusCodes.Status429TooManyRequests,
			IdentityErrorCodes.OtpDeliveryUnavailable => StatusCodes.Status503ServiceUnavailable,
			IdentityErrorCodes.OtpInvalid => StatusCodes.Status400BadRequest,
			IdentityErrorCodes.OtpExpired => StatusCodes.Status400BadRequest,
			IdentityErrorCodes.PasswordPolicyFailed => StatusCodes.Status400BadRequest,
			IdentityErrorCodes.PasswordChangeRequired => StatusCodes.Status403Forbidden,
			IdentityErrorCodes.ManagementScopeUnavailable => StatusCodes.Status403Forbidden,
			_ => StatusCodes.Status400BadRequest
		};
		var extensions = new Dictionary<string, object?>
		{
			["code"] = error.Code
		};
		return Results.Problem(
			statusCode: statusCode,
			title: "The request could not be completed.",
			detail: error.Description,
			extensions: extensions);
	}
}
