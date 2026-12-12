using System.Security.Cryptography;
using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application;
using FormPlatform.Integration.Contracts;
using FormPlatform.Integration.Domain;

namespace FormPlatform.Integration.Infrastructure;

internal sealed class IntegrationCredentialService(
	IIntegrationRepository integrations,
	IntegrationSecretFactory secrets,
	IClock clock) : IIntegrationCredentialIssuer
{
	public async Task<IntegrationCredentialIssue> IssueInitialSecretAsync(
		Guid integrationId,
		CancellationToken cancellationToken)
	{
		var integration = await integrations.FindByIdAsync(integrationId, cancellationToken)
			?? throw new InvalidOperationException("The Integration was not found.");
		var secret = secrets.Create();
		var record = integration.IssueClientSecret(secret.Hash, clock.UtcNow);
		await integrations.SaveChangesAsync(cancellationToken);
		return new IntegrationCredentialIssue(record.Id, secret.Secret, null);
	}
}
