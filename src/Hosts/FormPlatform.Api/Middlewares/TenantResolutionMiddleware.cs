using FormPlatform.Api.Tenancy;
using FormPlatform.Application.Abstractions.Tenancy;

namespace FormPlatform.Api.Middlewares;

internal sealed class TenantResolutionMiddleware(RequestDelegate next)
{
	public async Task InvokeAsync(
		HttpContext context,
		ITenantResolver resolver,
		ExternalRuntimeTenantResolver externalRuntimeResolver,
		ScopedTenantContext tenantContext)
	{
		TenantResolutionResult resolution;
		if (context.User.FindFirst("token_purpose")?.Value == "external_respondent")
		{
			resolution = await externalRuntimeResolver.ResolveAsync(context.User, context.RequestAborted);
		}
		else
		{
			resolution = await resolver.ResolveAsync(context.RequestAborted);
		}

		tenantContext.Set(resolution);
		await next(context);
	}
}
