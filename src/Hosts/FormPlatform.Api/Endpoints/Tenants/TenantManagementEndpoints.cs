using System.Security.Claims;
using FormPlatform.Api.Common;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.TenantManagement.Application.Tenants;
using FormPlatform.TenantManagement.Contracts.Tenants;
using Microsoft.AspNetCore.Mvc;

namespace FormPlatform.Api.Endpoints.Tenants;

internal static class TenantManagementEndpoints
{
	public static IEndpointRouteBuilder MapTenantManagementEndpoints(
		this IEndpointRouteBuilder endpoints,
		IHostEnvironment environment)
	{
		var platform = endpoints.MapGroup("/api/v1/platform/tenants")
			.RequireAuthorization("management")
			.AddEndpointFilter(PlatformAdminEndpointFilter.InvokeAsync);
		platform.MapPost("", CreateTenantAsync);
		platform.MapGet("", ListTenantsAsync);
		platform.MapGet("/{tenantId:guid}", GetTenantAsync);
		platform.MapPut("/{tenantId:guid}", UpdateTenantAsync);
		platform.MapPut("/{tenantId:guid}/status", SetTenantStatusAsync);

		var tenantManagement = endpoints.MapGroup("/api/v1/tenant-management")
			.AddEndpointFilter(TenantAdminEndpointFilter.InvokeAsync);
		if (environment.IsDevelopment() == false)
		{
			tenantManagement.RequireAuthorization("management");
		}

		tenantManagement.MapGet("/members", ListMembersAsync);
		tenantManagement.MapGet("/members/{membershipId:guid}", GetMemberAsync);
		tenantManagement.MapPost("/members/invitations", InviteMemberAsync);
		tenantManagement.MapPut("/members/{membershipId:guid}/role", ChangeMemberRoleAsync);
		tenantManagement.MapPut("/members/{membershipId:guid}/status", ChangeMemberStatusAsync);
		return endpoints;
	}

	private static async Task<IResult> CreateTenantAsync(
		[FromBody] CreateTenantRequest request,
		ClaimsPrincipal principal,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var platformUserId = ReadPlatformUserId(principal);
		var result = await tenants.CreateTenantAsync(platformUserId, request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> ListTenantsAsync(
		ClaimsPrincipal principal,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.ListTenantsAsync(ReadPlatformUserId(principal), cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> GetTenantAsync(
		Guid tenantId,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.GetTenantAsync(tenantId, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> SetTenantStatusAsync(
		Guid tenantId,
		[FromBody] ChangeTenantMemberStatusRequest request,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.SetTenantStatusAsync(tenantId, request.Status, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> UpdateTenantAsync(
		Guid tenantId,
		[FromBody] UpdateTenantRequest request,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.UpdateTenantAsync(tenantId, request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> ListMembersAsync(
		ITenantContext tenant,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.ListMembersAsync(tenant.TenantId, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> GetMemberAsync(
		Guid membershipId,
		ITenantContext tenant,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.GetMemberAsync(
			tenant.TenantId,
			membershipId,
			cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> InviteMemberAsync(
		[FromBody] InviteTenantMemberRequest request,
		ITenantContext tenant,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.InviteMemberAsync(tenant.TenantId, request, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> ChangeMemberRoleAsync(
		Guid membershipId,
		[FromBody] ChangeTenantMemberRoleRequest request,
		ITenantContext tenant,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.ChangeMemberRoleAsync(tenant.TenantId, membershipId, request.Role, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static async Task<IResult> ChangeMemberStatusAsync(
		Guid membershipId,
		[FromBody] ChangeTenantMemberStatusRequest request,
		ITenantContext tenant,
		ITenantAdministrationService tenants,
		CancellationToken cancellationToken)
	{
		var result = await tenants.ChangeMemberStatusAsync(tenant.TenantId, membershipId, request.Status, cancellationToken);
		return IdentityResultMapper.Map(result);
	}

	private static Guid ReadPlatformUserId(ClaimsPrincipal principal)
	{
		return Guid.TryParse(principal.FindFirst("sub")?.Value, out var platformUserId)
			? platformUserId
			: Guid.Empty;
	}
}
