using FormPlatform.TenantManagement.Application.Tenants;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.TenantManagement.Application;

public static class TenantManagementApplicationRegistration
{
	public static IServiceCollection AddTenantManagementApplication(this IServiceCollection services)
	{
		services.AddScoped<ITenantAccessService, TenantAccessService>();
		services.AddScoped<ITenantAdministrationService, TenantAdministrationService>();
		services.AddScoped<IExternalAdministratorProvisioningService, ExternalAdministratorProvisioningService>();
		return services;
	}
}
