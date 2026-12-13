using FormPlatform.Identity.Application.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.Identity.Application;

public static class IdentityApplicationRegistration
{
	public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
	{
		services.AddScoped<IAuthenticationService, AuthenticationService>();
		return services;
	}
}
