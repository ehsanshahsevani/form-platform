using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts;

namespace FormPlatform.Integration.Application;

public interface IIntegrationCredentialManagementService
{
	Task<Result<IntegrationCredentialIssue>> IssueAsync(
		Guid tenantId,
		Guid integrationId,
		DateTime? expiresAtUtc,
		CancellationToken cancellationToken);

	Task<Result<IntegrationCredentialIssue>> RotateAsync(
		Guid tenantId,
		Guid integrationId,
		Guid credentialId,
		DateTime? expiresAtUtc,
		CancellationToken cancellationToken);

	Task<Result> RevokeAsync(
		Guid tenantId,
		Guid integrationId,
		Guid credentialId,
		CancellationToken cancellationToken);

	Task<Result<IReadOnlyList<IntegrationCredentialDescriptor>>> ReadAsync(
		Guid tenantId,
		Guid integrationId,
		CancellationToken cancellationToken);
}
