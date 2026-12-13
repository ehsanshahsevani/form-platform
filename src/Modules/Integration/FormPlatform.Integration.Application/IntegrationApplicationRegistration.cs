using Microsoft.Extensions.DependencyInjection;
using FormPlatform.Integration.Application.ExternalIdentities;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Application.TokenExchange;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;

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
