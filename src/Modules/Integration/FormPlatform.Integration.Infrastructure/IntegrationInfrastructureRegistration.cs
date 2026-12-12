using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application;
using FormPlatform.Integration.Contracts;
using FormPlatform.TenantManagement.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.Integration.Infrastructure;

public static class IntegrationInfrastructureRegistration
{
	public static IServiceCollection AddIntegrationInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var connectionString = configuration.GetConnectionString("Integration")
			?? configuration.GetConnectionString("Forms");
		if (string.IsNullOrWhiteSpace(connectionString) == true)
		{
			throw new InvalidOperationException("The Integration SQL Server connection string is not configured.");
		}

		services.AddDbContext<IntegrationDbContext>(options => options.UseSqlServer(connectionString));
		services.AddSingleton(
			new TrustedIssuerSigningKeyResolver(
				new HttpClient(PublicHttpsHandlerFactory.Create())
				{
					Timeout = TimeSpan.FromSeconds(5)
				}));
		services.AddSingleton<IRuntimeAudienceCatalog, ConfiguredRuntimeAudienceCatalog>();
		services.AddScoped<IIntegrationRepository, EfIntegrationRepository>();
		services.AddSingleton<IntegrationSecretFactory>();
		services.AddScoped<IIntegrationCredentialIssuer, IntegrationCredentialService>();
		services.AddScoped<IIntegrationCredentialManagementService, IntegrationCredentialManagementService>();
		services.AddScoped<IIntegrationClientAuthenticator, IntegrationClientAuthenticator>();
		services.AddScoped<JwtExternalSubjectTokenValidator>();
		services.AddScoped<IExternalSubjectTokenValidator>(provider => provider.GetRequiredService<JwtExternalSubjectTokenValidator>());
		services.AddScoped<IDirectTrustTokenValidator>(provider => provider.GetRequiredService<JwtExternalSubjectTokenValidator>());
		services.AddScoped<IFormPlatformAccessTokenIssuer, FormPlatformAccessTokenIssuer>();
		return services;
	}
}
