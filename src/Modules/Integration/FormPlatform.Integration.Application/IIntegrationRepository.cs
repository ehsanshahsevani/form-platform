using IntegrationAggregate = FormPlatform.Integration.Domain.Integration;

namespace FormPlatform.Integration.Application;

public interface IIntegrationRepository
{
	Task<IntegrationAggregate?> FindByIdAsync(
		Guid integrationId,
		CancellationToken cancellationToken);

	Task<IntegrationAggregate?> FindByIdForTenantAsync(
		Guid integrationId,
		Guid tenantId,
		CancellationToken cancellationToken);

	Task<IReadOnlyList<IntegrationAggregate>> ListByTenantAsync(
		Guid tenantId,
		CancellationToken cancellationToken);

	Task<IntegrationAggregate?> FindByClientIdentifierAsync(
		string normalizedClientIdentifier,
		CancellationToken cancellationToken);

	Task AddAsync(
		IntegrationAggregate integration,
		CancellationToken cancellationToken);

	Task SaveChangesAsync(CancellationToken cancellationToken);
}
