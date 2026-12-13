using FormPlatform.Api.Common;
namespace FormPlatform.Api.Extensions;

public static class CorsRegistration
{
	public static IServiceCollection AddApiCors(
		this IServiceCollection services,
		IConfiguration configuration,
		IHostEnvironment environment)
	{
		var settings = new ApiCorsSettings();
		configuration.GetSection(ApiCorsSettings.SectionName).Bind(settings);

		var allowedOrigins = settings.AllowedOrigins
			.Where(origin => string.IsNullOrWhiteSpace(origin) == false)
			.Select(origin => origin.Trim())
			.ToArray();
		if (allowedOrigins.All(IsAllowedOrigin) == false && allowedOrigins.Length > 0)
		{
			throw new InvalidOperationException("CORS origins must be absolute HTTP or HTTPS origins without paths or wildcards.");
		}

		if (allowedOrigins.Length == 0 && environment.IsDevelopment() == false)
		{
			throw new InvalidOperationException("At least one CORS origin must be configured outside Development.");
		}

		services.AddCors(options =>
		{
			options.AddDefaultPolicy(policy =>
			{
				if (allowedOrigins.Length == 0 && environment.IsDevelopment() == true)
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

	private static bool IsAllowedOrigin(string origin)
	{
		if (Uri.TryCreate(origin, UriKind.Absolute, out var originUri) == false)
		{
			return false;
		}

		return (originUri.Scheme == Uri.UriSchemeHttp || originUri.Scheme == Uri.UriSchemeHttps)
			&& originUri.AbsolutePath == "/"
			&& string.IsNullOrWhiteSpace(originUri.Query) == true
			&& string.IsNullOrWhiteSpace(originUri.Fragment) == true
			&& string.IsNullOrWhiteSpace(originUri.UserInfo) == true
			&& origin.Contains('*', StringComparison.Ordinal) == false;
	}
}
