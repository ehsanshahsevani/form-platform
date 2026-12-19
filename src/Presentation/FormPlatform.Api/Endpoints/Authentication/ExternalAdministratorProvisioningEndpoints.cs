using System.Security.Claims;
using FormPlatform.Api.Common;
using FormPlatform.TenantManagement.Application.Tenants;

namespace FormPlatform.Api.Endpoints.Authentication;

internal static class ExternalAdministratorProvisioningEndpoints
{
	public static IEndpointRouteBuilder MapExternalAdministratorProvisioningEndpoints(
		this IEndpointRouteBuilder endpoints)
	{
		var provisioning = endpoints.MapGroup("/api/v1/provisioning")
			.RequireAuthorization("external-management");
		provisioning.MapPost("/platform-admin", EnsurePlatformAdministratorAsync);
		provisioning.MapPost("/tenant-admin", EnsureTenantAdministratorAsync);
		return endpoints;
	}

	private static async Task<IResult> EnsurePlatformAdministratorAsync(
		ClaimsPrincipal principal,
		IExternalAdministratorProvisioningService provisioning,
		CancellationToken cancellationToken)
	{
		if (TryReadExternalIdentity(principal, out var issuer, out var subject, out var phoneNumber, out var email) == false)
		{
			return ApiProblemResponses.Create(
				StatusCodes.Status400BadRequest,
				"identity.claims.required",
				"The request is invalid.",
				"The external token is missing required identity claims.");
		}

		var result = await provisioning.EnsurePlatformAdministratorAsync(
			issuer,
			subject,
			phoneNumber,
			email,
			cancellationToken);
		return Results.Ok(result);
	}

	private static async Task<IResult> EnsureTenantAdministratorAsync(
		ClaimsPrincipal principal,
		IExternalAdministratorProvisioningService provisioning,
		CancellationToken cancellationToken)
	{
		if (TryReadExternalIdentity(principal, out var issuer, out var subject, out var phoneNumber, out var email) == false)
		{
			return ApiProblemResponses.Create(
				StatusCodes.Status400BadRequest,
				"identity.claims.required",
				"The request is invalid.",
				"The external token is missing required identity claims.");
		}

		if (Guid.TryParse(principal.FindFirstValue("tenant_id"), out var integrationTenantId) == false
			|| integrationTenantId == Guid.Empty)
		{
			return ApiProblemResponses.Create(
				StatusCodes.Status403Forbidden,
				"tenant.scope.mismatch",
				"The request is not authorized.");
		}

		var externalLabIdValue = principal.FindFirstValue("lab_id");
		if (Guid.TryParse(externalLabIdValue, out var externalLabId) == true
			&& externalLabId != integrationTenantId)
		{
			return ApiProblemResponses.Create(
				StatusCodes.Status403Forbidden,
				"tenant.scope.mismatch",
				"The request is not authorized.");
		}

		var result = await provisioning.EnsureTenantAdministratorAsync(
			issuer,
			subject,
			phoneNumber,
			email,
			integrationTenantId,
			cancellationToken);
		return Results.Ok(result);
	}

	private static bool TryReadExternalIdentity(
		ClaimsPrincipal principal,
		out string issuer,
		out string subject,
		out string phoneNumber,
		out string? email)
	{
		issuer = principal.FindFirstValue("external_issuer") ?? string.Empty;
		subject = principal.FindFirstValue("external_sub") ?? string.Empty;
		phoneNumber = principal.FindFirstValue("phone_number") ?? string.Empty;
		email = principal.FindFirstValue("email");

		return string.IsNullOrWhiteSpace(issuer) == false
			&& string.IsNullOrWhiteSpace(subject) == false
			&& string.IsNullOrWhiteSpace(phoneNumber) == false;
	}
}
