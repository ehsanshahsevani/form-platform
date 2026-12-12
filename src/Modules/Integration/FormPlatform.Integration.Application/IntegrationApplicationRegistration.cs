using Microsoft.Extensions.DependencyInjection;
using FormPlatform.Integration.Contracts;

namespace FormPlatform.Integration.Application;

public static class IntegrationApplicationRegistration
{
	public static IServiceCollection AddIntegrationApplication(this IServiceCollection services)
	{
		services.AddSingleton<IntegrationExternalIdentityPolicy>();
		services.AddSingleton<ITokenExchangeAuthorizationPolicy, TokenExchangeAuthorizationPolicy>();
		services.AddSingleton<OAuthTokenExchangeRequestValidator>();
		services.AddSingleton<OAuthTokenExchangeErrorMapper>();
		services.AddSingleton<IIntegrationRuntimeAccessPolicy, IntegrationRuntimeAccessPolicy>();
		services.AddScoped<IIntegrationRegistrationService, IntegrationRegistrationService>();
		services.AddScoped<IIntegrationLifecycleService, IntegrationLifecycleService>();
		services.AddScoped<IIntegrationManagementService, IntegrationManagementService>();
		services.AddScoped<ITokenExchangeService, TokenExchangeService>();
		services.AddScoped<ExternalIdentityResolver>();
		services.AddScoped<IDirectTrustAuthenticator>(serviceProvider =>
			serviceProvider.GetRequiredService<ExternalIdentityResolver>());
		return services;
	}
}
