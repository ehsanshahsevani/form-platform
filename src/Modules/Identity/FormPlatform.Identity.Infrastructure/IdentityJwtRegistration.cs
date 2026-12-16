using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.Identity.Infrastructure.Configuration;
using FormPlatform.Identity.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace FormPlatform.Identity.Infrastructure;

public static class IdentityJwtRegistration
{
	public static IServiceCollection AddIdentityJwtAuthentication(
		this IServiceCollection services,
		IConfiguration configuration,
		IHostEnvironment environment)
	{
		var settings = configuration
			.GetSection("Authentication:Jwt")
			.Get<JwtAuthenticationSettings>() ?? new JwtAuthenticationSettings();
		var keyRing = RsaJwtKeyRing.Create(settings, environment.IsDevelopment());
		services.AddSingleton(keyRing);
		services.AddScoped<IManagementTokenIssuer, JwtManagementTokenIssuer>();
		services.AddSingleton<IJwtAccessTokenSigner, JwtAccessTokenSigner>();
		services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
			.AddJwtBearer(options =>
			{
				options.MapInboundClaims = false;
				options.TokenValidationParameters = new TokenValidationParameters
				{
					ValidateIssuer = true,
					ValidIssuer = keyRing.Issuer,
					ValidateAudience = true,
					ValidAudiences = keyRing.ValidAudiences,
					ValidateIssuerSigningKey = true,
					IssuerSigningKeys = keyRing.ValidationKeys,
					ValidateLifetime = true,
					ClockSkew = TimeSpan.FromSeconds(30),
					ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
					NameClaimType = "sub"
				};
			});
		services.AddAuthorization(options =>
		{
			options.AddPolicy(
				"management",
				policy => policy
					.RequireAuthenticatedUser()
					.RequireClaim("token_purpose", "management"));
			options.AddPolicy(
				"management-or-external",
				policy =>
				{
					policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, "DirectTrust");
					policy.RequireAuthenticatedUser();
					policy.RequireAssertion(context =>
						context.User.HasClaim("token_purpose", "management")
						|| context.User.HasClaim("token_purpose", "external_respondent"));
				});
			options.AddPolicy(
				"external-management",
				policy => policy
					.AddAuthenticationSchemes("DirectTrust")
					.RequireAuthenticatedUser()
					.RequireClaim("token_purpose", "external_respondent"));
		});
		return services;
	}
}
