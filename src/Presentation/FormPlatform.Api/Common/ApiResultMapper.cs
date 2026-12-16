using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Common;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Modules.Forms.Contracts.Common;
using FormPlatform.TenantManagement.Contracts.Common;

namespace FormPlatform.Api.Common;

internal static class ApiResultMapper
{
	public static IResult Map<T>(Result<T> result, Func<T, IResult> onSuccess)
	{
		if (result.IsSuccess == true)
		{
			return onSuccess(result.Value);
		}

		return MapError(result.Error);
	}

	public static IResult Map<T>(Result<T> result)
	{
		return Map(result, Results.Ok);
	}

	public static IResult Map(Result result)
	{
		if (result.IsSuccess == true)
		{
			return Results.NoContent();
		}

		return MapError(result.Error);
	}

	private static IResult MapError(Error? error)
	{
		if (error is null)
		{
			return ApiProblemResponses.ForStatusCode(StatusCodes.Status500InternalServerError);
		}

		var statusCode = MapStatusCode(error.Code);
		return ApiProblemResponses.FromError(error, statusCode);
	}

	private static int MapStatusCode(string code)
	{
		return code switch
		{
			FormErrorCodes.NotFound or SubmissionErrorCodes.NotFound
				or TenantManagementErrorCodes.NotFound or TenantManagementErrorCodes.UserNotFound
			or IntegrationErrorCodes.NotFound or IntegrationErrorCodes.TenantUnavailable
				=> StatusCodes.Status404NotFound,
			FormErrorCodes.Conflict or FormErrorCodes.InvalidTransition
				or FormErrorCodes.ConcurrencyConflict or SubmissionErrorCodes.VersionNotPublished
				or TenantManagementErrorCodes.MembershipConflict or TenantManagementErrorCodes.TenantCodeConflict
				or TenantManagementErrorCodes.MembershipTransitionConflict
				or TenantManagementErrorCodes.LastTenantAdminRequired
				or IntegrationErrorCodes.ClientIdentifierConflict
				=> StatusCodes.Status409Conflict,
			FormErrorCodes.Invalid or FormErrorCodes.InvalidSchema or TenantErrorCodes.Required
				or SubmissionErrorCodes.InvalidData or TenantManagementErrorCodes.InvalidRequest
				or IntegrationErrorCodes.InvalidRegistration
				or IdentityErrorCodes.InvalidSelectionTicket or IdentityErrorCodes.ExpiredSelectionTicket
				or IdentityErrorCodes.OtpInvalid or IdentityErrorCodes.OtpExpired
				or IdentityErrorCodes.PasswordPolicyFailed
				=> StatusCodes.Status400BadRequest,
			SubmissionErrorCodes.RespondentNotAuthorized
				or TenantManagementErrorCodes.MembershipRequired or TenantManagementErrorCodes.MembershipInactive
				or TenantManagementErrorCodes.TenantUnavailable or TenantManagementErrorCodes.PlatformRoleRequired
				or TenantManagementErrorCodes.PlatformAdminRequired or TenantManagementErrorCodes.TenantAdminRequired
				or IdentityErrorCodes.PasswordChangeRequired or IdentityErrorCodes.ManagementScopeUnavailable
				or IntegrationErrorCodes.Inactive or IntegrationErrorCodes.PermissionDenied
				=> StatusCodes.Status403Forbidden,
			IdentityErrorCodes.InvalidCredentials or IdentityErrorCodes.PlatformUserDisabled
				or IdentityErrorCodes.InvalidRefreshToken or IdentityErrorCodes.RefreshTokenReuseDetected
				or IdentityErrorCodes.SessionRevoked or IntegrationErrorCodes.InvalidClientCredentials
				or IntegrationErrorCodes.InvalidExternalAssertion
				=> StatusCodes.Status401Unauthorized,
			IdentityErrorCodes.AccountLocked or IdentityErrorCodes.OtpRateLimited
				=> StatusCodes.Status429TooManyRequests,
			IdentityErrorCodes.OtpDeliveryUnavailable
				=> StatusCodes.Status503ServiceUnavailable,
			_ => StatusCodes.Status500InternalServerError
		};
	}
}
