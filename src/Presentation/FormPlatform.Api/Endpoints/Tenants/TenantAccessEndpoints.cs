using FormPlatform.Api.Common;
using FormPlatform.TenantManagement.Application.Tenants;
using FormPlatform.TenantManagement.Contracts.Tenants;
using Microsoft.AspNetCore.Mvc;

namespace FormPlatform.Api.Endpoints.Tenants;

internal static class TenantAccessEndpoints
{
	public static IEndpointRouteBuilder MapTenantAccessEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var access = endpoints.MapGroup("/api/v1/tenant-access");
		access.MapPost("/available", ReadAvailableTenantsAsync).AllowAnonymous();
		access.MapPost("/select", SelectTenantAsync).AllowAnonymous();
		access.MapPost("/select-platform", SelectPlatformScopeAsync).AllowAnonymous();
		access.MapPost("/accept-invitation", AcceptInvitationAsync).AllowAnonymous();
		return endpoints;
	}

	private static async Task<IResult> ReadAvailableTenantsAsync(
		[FromBody] SelectionTicketRequest request,
		ITenantAccessService tenantAccess,
		CancellationToken cancellationToken)
	{
		var result = await tenantAccess.ReadAvailableTenantsAsync(request.SelectionTicket, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> SelectTenantAsync(
		[FromBody] TenantSelectionRequest request,
		ITenantAccessService tenantAccess,
		CancellationToken cancellationToken)
	{
		var result = await tenantAccess.SelectTenantAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> SelectPlatformScopeAsync(
		[FromBody] PlatformScopeSelectionRequest request,
		ITenantAccessService tenantAccess,
		CancellationToken cancellationToken)
	{
		var result = await tenantAccess.SelectPlatformScopeAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> AcceptInvitationAsync(
		[FromBody] AcceptTenantInvitationRequest request,
		ITenantAccessService tenantAccess,
		CancellationToken cancellationToken)
	{
		var result = await tenantAccess.AcceptInvitationAsync(request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}
}

public sealed record SelectionTicketRequest(string SelectionTicket);
