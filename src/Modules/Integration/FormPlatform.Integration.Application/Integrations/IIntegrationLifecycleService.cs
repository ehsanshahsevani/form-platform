using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Domain.Integrations;

namespace FormPlatform.Integration.Application.Integrations;

public interface IIntegrationLifecycleService
{
	Task<Result> DisableAsync(
		Guid integrationId,
		CancellationToken cancellationToken);

	Task<Result> ActivateAsync(
		Guid integrationId,
		CancellationToken cancellationToken);

	Task<Result> RevokeAsync(
		Guid integrationId,
		CancellationToken cancellationToken);

	Task<Result> GrantPermissionAsync(
		Guid integrationId,
		IntegrationPermission permission,
		CancellationToken cancellationToken);

	Task<Result> RevokePermissionAsync(
		Guid integrationId,
		IntegrationPermission permission,
		CancellationToken cancellationToken);
}
