namespace FormPlatform.Api;

public static class CorsRegistration
{
	public static IServiceCollection AddApiCors(this IServiceCollection services, IConfiguration configuration)
	{
		var settings = new ApiCorsSettings();
		configuration.GetSection(ApiCorsSettings.SectionName).Bind(settings);

		var allowedOrigins = settings.AllowedOrigins
			.Where(origin => string.IsNullOrWhiteSpace(origin) == false)
			.Select(origin => origin.Trim())
			.ToArray();

		services.AddCors(options =>
		{
			options.AddDefaultPolicy(policy =>
			{
				if (allowedOrigins.Length == 0)
				{
					policy.AllowAnyOrigin();
				}
				else
				{
					policy.WithOrigins(allowedOrigins);
				}

				policy.AllowAnyHeader();
				policy.AllowAnyMethod();
			});
		});

		return services;
	}
}
