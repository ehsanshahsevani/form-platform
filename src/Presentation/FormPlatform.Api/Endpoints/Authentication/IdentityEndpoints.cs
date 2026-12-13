using System.Security.Claims;
using FormPlatform.Api.Common;
using FormPlatform.Identity.Application.Authentication;
using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace FormPlatform.Api.Endpoints.Authentication;

internal static class IdentityEndpoints
{
	public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var identity = endpoints.MapGroup("/api/v1/identity")
			.RequireAuthorization("management");
		identity.MapPost("/login/password", LoginAsync).AllowAnonymous().RequireRateLimiting("identity-anonymous");
		identity.MapPost("/login/otp/request", RequestLoginOtpAsync).AllowAnonymous().RequireRateLimiting("identity-anonymous");
		identity.MapPost("/login/otp/verify", LoginWithOtpAsync).AllowAnonymous().RequireRateLimiting("identity-anonymous");
		identity.MapPost("/password-recovery/otp/request", RequestPasswordRecoveryOtpAsync).AllowAnonymous().RequireRateLimiting("identity-anonymous");
		identity.MapPost("/password-recovery", RecoverPasswordAsync).AllowAnonymous().RequireRateLimiting("identity-anonymous");
		identity.MapPost("/refresh", RefreshAsync).AllowAnonymous().RequireRateLimiting("identity-anonymous");
		identity.MapPost("/logout", LogoutAsync).RequireAuthorization();
		identity.MapPost("/logout-all", LogoutAllAsync).RequireAuthorization();
		identity.MapPost("/password/change", ChangePasswordAsync).RequireAuthorization();
		identity.MapGet("/me", GetCurrentUserAsync).RequireAuthorization();
		return endpoints;
	}

	private static async Task<IResult> LoginAsync(
		[FromBody] LoginRequest request,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		var result = await authentication.LoginAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> RequestLoginOtpAsync(
		[FromBody] OtpRequest request,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		var result = await authentication.RequestLoginOtpAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> LoginWithOtpAsync(
		[FromBody] OtpVerificationRequest request,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		var result = await authentication.LoginWithOtpAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> RequestPasswordRecoveryOtpAsync(
		[FromBody] OtpRequest request,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		var result = await authentication.RequestPasswordRecoveryOtpAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> RecoverPasswordAsync(
		[FromBody] PasswordRecoveryRequest request,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		var result = await authentication.RecoverPasswordAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> RefreshAsync(
		[FromBody] RefreshTokenRequest request,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		var result = await authentication.RefreshAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> LogoutAsync(
		ClaimsPrincipal principal,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		if (Guid.TryParse(principal.FindFirstValue("sid"), out var sessionId) == false || sessionId == Guid.Empty)
		{
			return Results.Unauthorized();
		}

		var result = await authentication.LogoutAsync(sessionId, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> LogoutAllAsync(
		ClaimsPrincipal principal,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		if (Guid.TryParse(principal.FindFirstValue("sub"), out var platformUserId) == false
			|| platformUserId == Guid.Empty)
		{
			return Results.Unauthorized();
		}

		var result = await authentication.LogoutAllAsync(platformUserId, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> ChangePasswordAsync(
		[FromBody] PasswordChangeRequest request,
		ClaimsPrincipal principal,
		IAuthenticationService authentication,
		CancellationToken cancellationToken)
	{
		if (Guid.TryParse(principal.FindFirstValue("sub"), out var platformUserId) == false
			|| platformUserId == Guid.Empty)
		{
			return Results.Unauthorized();
		}

		var result = await authentication.ChangePasswordAsync(platformUserId, request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> GetCurrentUserAsync(
		ClaimsPrincipal principal,
		IPlatformUserStore users,
		CancellationToken cancellationToken)
	{
		if (Guid.TryParse(principal.FindFirstValue("sub"), out var platformUserId) == false
			|| platformUserId == Guid.Empty)
		{
			return Results.Unauthorized();
		}

		var user = await users.FindByIdAsync(platformUserId, cancellationToken);
		if (user is null || user.Status != PlatformUserStatus.Active)
		{
			return Results.Unauthorized();
		}

		return Results.Ok(
			new CurrentPlatformUserResponse(
				user.Id,
				user.PhoneNumber.Value,
				user.Email.Value));
	}
}
