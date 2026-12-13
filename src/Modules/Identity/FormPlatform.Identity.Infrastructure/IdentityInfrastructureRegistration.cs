using FormPlatform.Identity.Application.Authentication;
using FormPlatform.Identity.Application.Common;
using FormPlatform.Identity.Application.Otp;
using FormPlatform.Identity.Application.Passwords;
using FormPlatform.Identity.Application.Tokens;
using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.Identity.Domain.Users;
using FormPlatform.Identity.Infrastructure.Configuration;
using FormPlatform.Identity.Infrastructure.Persistence;
using FormPlatform.Identity.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FormPlatform.Identity.Infrastructure;

public static class IdentityInfrastructureRegistration
{
	public static IServiceCollection AddIdentityInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration,
		IHostEnvironment environment)
	{
		var connectionString = configuration.GetConnectionString("Identity")
			?? configuration.GetConnectionString("Forms");
		if (string.IsNullOrWhiteSpace(connectionString) == true)
		{
			throw new InvalidOperationException("The Identity database connection string is not configured.");
		}

		var databaseProvider = configuration["Database:Provider"] ?? "PostgreSql";
		var isSqlServer = string.Equals(
			databaseProvider,
			"SqlServer",
			StringComparison.OrdinalIgnoreCase) == true;

		var settings = configuration
			.GetSection("Identity:Security")
			.Get<IdentitySecuritySettings>() ?? new IdentitySecuritySettings();
		Validate(settings);
		var otpHashKey = ResolveOtpHashKey(settings, environment);

		services.AddDbContext<IdentityDbContext>(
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
		services.AddSingleton<IIdentityConfiguration>(new ConfiguredIdentityConfiguration(settings));
		services.AddScoped<IPlatformUserStore, EfPlatformUserStore>();
		services.AddScoped<IPlatformUserDirectory, PlatformUserDirectory>();
		services.AddScoped<IPlatformAdminBootstrapper, PlatformAdminBootstrapper>();
		services.AddScoped<IPlatformPasswordCredentialStore, EfPlatformPasswordCredentialStore>();
		services.AddScoped<IAuthenticationSessionStore, EfAuthenticationSessionStore>();
		services.AddScoped<IPlatformSessionTicketStore, EfPlatformSessionTicketStore>();
		services.AddScoped<IPlatformSessionTicketValidator, PlatformSessionTicketValidator>();
		services.AddScoped<FormPlatform.Identity.Application.Otp.IOtpChallengeStore, EfOtpChallengeStore>();
		services.AddScoped<IPasswordHasher<PlatformUser>, PasswordHasher<PlatformUser>>();
		services.AddScoped<IPlatformPasswordHasher, AspNetPlatformPasswordHasher>();
		services.AddSingleton<ISelectionTicketTokenFactory, OpaqueTokenFactory>();
		services.AddSingleton<IRefreshTokenFactory, OpaqueTokenFactory>();
		services.AddSingleton<IOtpHashService>(new HmacOtpHashService(otpHashKey));

		if (environment.IsDevelopment() == true)
		{
			services.AddScoped<IOtpCodeSender, DevelopmentOtpCodeSender>();
		}
		else
		{
			services.AddScoped<IOtpCodeSender, UnavailableOtpCodeSender>();
		}

		return services;
	}

	private static byte[] ResolveOtpHashKey(IdentitySecuritySettings settings, IHostEnvironment environment)
	{
		if (string.IsNullOrWhiteSpace(settings.OtpHashKey) == false)
		{
			try
			{
				var configuredKey = Convert.FromBase64String(settings.OtpHashKey);
				if (configuredKey.Length < 32)
				{
					throw new InvalidOperationException("The OTP hash key must contain at least 256 bits.");
				}

				return configuredKey;
			}
			catch (FormatException exception)
			{
				throw new InvalidOperationException("The OTP hash key must be Base64 encoded.", exception);
			}
		}

		if (environment.IsDevelopment() == true)
		{
			return System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
		}

		throw new InvalidOperationException("The OTP hash key is required outside Development.");
	}

	private static void Validate(IdentitySecuritySettings settings)
	{
		if (settings.AccessTokenLifetimeMinutes <= 0
			|| settings.RefreshTokenLifetimeDays <= 0
			|| settings.SelectionTicketLifetimeMinutes <= 0
			|| settings.OtpLifetimeMinutes <= 0
			|| settings.LockoutDurationMinutes <= 0
			|| settings.MaximumFailedPasswordAttempts <= 0
			|| settings.MaximumOtpAttempts <= 0
			|| settings.MaximumOtpRequestsPerWindow <= 0
			|| settings.OtpRequestWindowMinutes <= 0)
		{
			throw new InvalidOperationException("Identity security settings must contain positive limits and lifetimes.");
		}
	}
}
