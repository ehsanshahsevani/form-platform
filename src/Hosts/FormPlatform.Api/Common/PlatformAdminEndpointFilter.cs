using FormPlatform.Identity.Contracts.Users;

namespace FormPlatform.Api.Common;

internal static class PlatformAdminEndpointFilter
{
	public static async ValueTask<object?> InvokeAsync(
		EndpointFilterInvocationContext context,
		EndpointFilterDelegate next)
	{
		var principal = context.HttpContext.User;
		if (principal.Identity is null || principal.Identity.IsAuthenticated == false)
		{
			return Results.Unauthorized();
		}

		var userIdValue = principal.FindFirst("sub")?.Value;
		if (Guid.TryParse(userIdValue, out var userId) == false || userId == Guid.Empty)
		{
			return Results.Forbid();
		}

		var roles = context.HttpContext.RequestServices.GetRequiredService<IPlatformRoleReader>();
		var platformRoles = await roles.ReadRolesAsync(userId, context.HttpContext.RequestAborted);
		if (platformRoles.Contains(PlatformRole.PlatformAdmin) == false)
		{
			return Results.Forbid();
		}

		return await next(context);
	}
}
