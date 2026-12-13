using System.Threading.RateLimiting;

namespace FormPlatform.Api.Extensions;

public static class ApiRateLimitingRegistration
{
	public static IServiceCollection AddApiRateLimiting(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var runtimePermitLimit = configuration.GetValue("RateLimiting:Runtime:PermitLimit", 120);
		var runtimeWindowSeconds = configuration.GetValue("RateLimiting:Runtime:WindowSeconds", 60);
		if (runtimePermitLimit <= 0 || runtimeWindowSeconds <= 0)
		{
			throw new InvalidOperationException("Runtime rate-limit values must be greater than zero.");
		}

		services.AddRateLimiter(options =>
		{
			options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
			options.AddPolicy("identity-anonymous", context =>
				RateLimitPartition.GetFixedWindowLimiter(
					context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
					_ => new FixedWindowRateLimiterOptions
					{
						PermitLimit = 10,
						Window = TimeSpan.FromMinutes(1),
						QueueLimit = 0,
						AutoReplenishment = true
					}));
            
			options.AddPolicy("runtime", context =>
				RateLimitPartition.GetFixedWindowLimiter(
					context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
					_ => new FixedWindowRateLimiterOptions
					{
						PermitLimit = runtimePermitLimit,
						Window = TimeSpan.FromSeconds(runtimeWindowSeconds),
						QueueLimit = 0,
						AutoReplenishment = true
					}));
		});

		return services;
	}
}
