namespace FormPlatform.Integration.Application;

public interface IRuntimeAudienceCatalog
{
	IReadOnlySet<string> RuntimeAudiences { get; }
}
