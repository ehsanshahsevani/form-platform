using FormPlatform.Integration.Application;
using FormPlatform.Integration.Domain;
using Microsoft.EntityFrameworkCore;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integration;

namespace FormPlatform.Integration.Infrastructure;

internal sealed class EfIntegrationRepository(IntegrationDbContext db) : IIntegrationRepository
{
	public async Task<IntegrationAggregate?> FindByIdAsync(
		Guid integrationId,
		CancellationToken cancellationToken)
	{
		return await db.Integrations
			.Where(integration => integration.Id == integrationId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<IntegrationAggregate?> FindByIdForTenantAsync(
		Guid integrationId,
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		return await db.Integrations
			.Where(integration => integration.Id == integrationId)
			.Where(integration => integration.TenantId == tenantId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<IntegrationAggregate>> ListByTenantAsync(
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		return await db.Integrations
			.AsNoTracking()
			.Where(integration => integration.TenantId == tenantId)
			.OrderBy(integration => integration.Name)
			.ToListAsync(cancellationToken);
	}

	public async Task<IntegrationAggregate?> FindByClientIdentifierAsync(
		string normalizedClientIdentifier,
		CancellationToken cancellationToken)
	{
		return await db.Integrations
			.Where(integration => integration.NormalizedClientIdentifier == normalizedClientIdentifier)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task AddAsync(
		IntegrationAggregate integration,
		CancellationToken cancellationToken)
	{
		await db.Integrations.AddAsync(integration, cancellationToken);
	}

	public async Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		await db.SaveChangesAsync(cancellationToken);
	}
}
