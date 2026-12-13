using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.TenantManagement.Contracts.Memberships;

namespace FormPlatform.Api.Common;

internal static class TenantAdminEndpointFilter
{
	public static async ValueTask<object?> InvokeAsync(
		EndpointFilterInvocationContext context,
		EndpointFilterDelegate next)
	{
		var services = context.HttpContext.RequestServices;
		var tenant = services.GetRequiredService<ITenantContext>();
		var environment = services.GetRequiredService<IHostEnvironment>();
		if (environment.IsDevelopment() == true
			&& tenant.Source == TenantResolutionSource.DevelopmentHeader)
		{
			return await next(context);
		}

		var principal = context.HttpContext.User;
		if (principal.Identity?.IsAuthenticated != true)
		{
			return Results.Unauthorized();
		}

		var userIdValue = principal.FindFirst("sub")?.Value;
		if (Guid.TryParse(userIdValue, out var userId) == false || userId == Guid.Empty)
		{
			return Results.Forbid();
		}

		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Results.Forbid();
		}

		var accessChecker = services.GetRequiredService<IManagementScopeAccessChecker>();
		var hasTenantAdminRole = await accessChecker.HasActiveTenantScopeAsync(
			userId,
			tenant.TenantId,
			TenantRole.TenantAdmin.ToString(),
			context.HttpContext.RequestAborted);
		if (hasTenantAdminRole == false)
		{
			return Results.Forbid();
		}

		return await next(context);
	}
}
