using FormPlatform.Api.Common;
namespace FormPlatform.Api.Extensions;

public static class CorsRegistration
{
	public static IServiceCollection AddApiCors(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var settings = new ApiCorsSettings();
		configuration.GetSection(ApiCorsSettings.SectionName).Bind(settings);

		var allowedOrigins = settings.AllowedOrigins
			.Where(origin => string.IsNullOrWhiteSpace(origin) == false)
			.Select(origin => origin.Trim())
			.ToArray();
		var allowsAnyOrigin = allowedOrigins.Length == 0
			|| allowedOrigins.Contains("*", StringComparer.Ordinal);
		var specificOrigins = allowedOrigins
			.Where(origin => origin != "*")
			.ToArray();

		if (specificOrigins.Any(origin => IsAllowedOrigin(origin) == false))
		{
			throw new InvalidOperationException("CORS origins must be absolute HTTP or HTTPS origins without paths or wildcards.");
		}

		services.AddCors(options =>
		{
			options.AddDefaultPolicy(policy =>
			{
				if (allowsAnyOrigin == true)
				{
					policy.AllowAnyOrigin();
				}
				else
				{
					policy.WithOrigins(specificOrigins);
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
