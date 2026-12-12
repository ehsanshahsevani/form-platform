using FormPlatform.Identity.Contracts;
using FormPlatform.TenantManagement.Application;
using FormPlatform.TenantManagement.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.TenantManagement.Infrastructure;

public static class TenantManagementInfrastructureRegistration
{
	public static IServiceCollection AddTenantManagementInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var connectionString = configuration.GetConnectionString("TenantManagement")
			?? configuration.GetConnectionString("Identity")
			?? configuration.GetConnectionString("Forms");
		if (string.IsNullOrWhiteSpace(connectionString) == true)
		{
			throw new InvalidOperationException("The TenantManagement SQL Server connection string is not configured.");
		}

		services.AddDbContext<TenantManagementDbContext>(options => options.UseSqlServer(connectionString));
		services.AddScoped<ITenantMembershipStore, EfTenantMembershipStore>();
		services.AddScoped<ITenantAdministrationRepository, EfTenantAdministrationRepository>();
		services.AddScoped<IPlatformRoleBootstrapper, PlatformRoleBootstrapper>();
		services.AddScoped<EfTenantManagementReader>();
		services.AddScoped<ITenantMembershipReader>(provider => provider.GetRequiredService<EfTenantManagementReader>());
		services.AddScoped<ITenantDirectoryReader>(provider => provider.GetRequiredService<EfTenantManagementReader>());
		services.AddScoped<IManagementScopeAccessChecker>(provider => provider.GetRequiredService<EfTenantManagementReader>());
		services.AddScoped<IPlatformRoleReader>(provider => provider.GetRequiredService<EfTenantManagementReader>());
		return services;
	}
}
