using FormPlatform.Integration.Application;
using Microsoft.Extensions.Configuration;

namespace FormPlatform.Integration.Infrastructure;

internal sealed class ConfiguredRuntimeAudienceCatalog(IConfiguration configuration) : IRuntimeAudienceCatalog
{
	public IReadOnlySet<string> RuntimeAudiences
	{
		get
		{
			var runtimeAudiences = configuration
				.GetSection("Authentication:Jwt:RuntimeAudiences")
				.GetChildren()
				.Select(audience => audience.Value)
				.OfType<string>()
				.Where(audience => string.IsNullOrWhiteSpace(audience) == false)
				.ToHashSet(StringComparer.Ordinal);
			return runtimeAudiences;
		}
	}
}
