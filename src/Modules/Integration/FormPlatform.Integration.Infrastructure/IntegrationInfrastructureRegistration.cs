using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Infrastructure.Persistence;
using FormPlatform.Integration.Infrastructure.Services;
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
			throw new InvalidOperationException("The Integration database connection string is not configured.");
		}

		var databaseProvider = configuration["Database:Provider"] ?? "PostgreSql";
		var isSqlServer = string.Equals(
			databaseProvider,
			"SqlServer",
			StringComparison.OrdinalIgnoreCase) == true;

		services.AddDbContext<IntegrationDbContext>(
			options =>
			{
				if (isSqlServer == true)
				{
					options.UseSqlServer(connectionString);
				}
				else
				{
					options.UseNpgsql(connectionString);
				}
			});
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
