using System.Security.Claims;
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
			return Results.BadRequest(new { error = "The external token is missing required identity claims." });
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
			return Results.BadRequest(new { error = "The external token is missing required identity claims." });
		}

		if (Guid.TryParse(principal.FindFirstValue("lab_id"), out var labId) == false
			|| labId == Guid.Empty
			|| Guid.TryParse(principal.FindFirstValue("tenant_id"), out var integrationTenantId) == false
			|| integrationTenantId != labId)
		{
			return Results.Forbid();
		}

		var result = await provisioning.EnsureTenantAdministratorAsync(
			issuer,
			subject,
			phoneNumber,
			email,
			labId,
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
