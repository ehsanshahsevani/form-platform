using FormPlatform.Integration.Contracts;

namespace FormPlatform.Integration.Application;

public interface IIntegrationCredentialIssuer
{
	Task<IntegrationCredentialIssue> IssueInitialSecretAsync(
		Guid integrationId,
	CancellationToken cancellationToken);
}
