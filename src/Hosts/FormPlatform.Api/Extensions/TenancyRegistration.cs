using FormPlatform.Api.Middlewares;
using FormPlatform.Api.Tenancy;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Infrastructure.Tenancy;
using FormPlatform.Infrastructure.Tenancy.Development;
using FormPlatform.TenantManagement.Contracts.Memberships;

namespace FormPlatform.Api.Extensions;

public static class TenancyRegistration
{
	public static IServiceCollection AddTenancy(this IServiceCollection services, IHostEnvironment environment)
	{
		services.AddHttpContextAccessor();
		services.AddScoped<ScopedTenantContext>();
		services.AddScoped<ITenantContext>(ResolveTenantContext);

		if (environment.IsDevelopment())
		{
			services.AddScoped<ITenantMembershipReader, DevelopmentStubTenantMembershipReader>();
			services.AddScoped<ITenantResolver, DevelopmentHeaderTenantResolver>();
		}
		else
		{
			services.AddScoped<ITenantMembershipReader, UnavailableTenantMembershipReader>();
			services.AddScoped<ITenantResolver, AuthenticatedTenantResolver>();
		}

		return services;
	}

	public static IApplicationBuilder UseTenantResolution(this IApplicationBuilder app)
	{
		return app.UseMiddleware<TenantResolutionMiddleware>();
	}

	private static ITenantContext ResolveTenantContext(IServiceProvider services)
	{
		return services.GetRequiredService<ScopedTenantContext>();
	}
}
