using FormPlatform.Application.Abstractions.Tenancy;

namespace FormPlatform.Api;

internal sealed class TenantResolutionMiddleware(RequestDelegate next)
{
	public async Task InvokeAsync(HttpContext context, ITenantResolver resolver, ScopedTenantContext tenantContext)
	{
		var resolution = await resolver.ResolveAsync(context.RequestAborted);
		tenantContext.Set(resolution);
		await next(context);
	}
}
