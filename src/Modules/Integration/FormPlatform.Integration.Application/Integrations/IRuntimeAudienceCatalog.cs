namespace FormPlatform.Integration.Application.Integrations;

public interface IRuntimeAudienceCatalog
{
	IReadOnlySet<string> RuntimeAudiences { get; }
}
