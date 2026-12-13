using FormPlatform.Integration.Contracts.TokenExchange;

namespace FormPlatform.Integration.Application.Integrations;

public interface IIntegrationCredentialIssuer
{
	Task<IntegrationCredentialIssue> IssueInitialSecretAsync(
		Guid integrationId,
	CancellationToken cancellationToken);
}
