using Microsoft.EntityFrameworkCore;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Integration.Infrastructure.Persistence;

public sealed class IntegrationDbContext(DbContextOptions<IntegrationDbContext> options) : DbContext(options)
{
	public DbSet<IntegrationAggregate> Integrations
	{
		get
		{
			return Set<IntegrationAggregate>();
		}
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(IntegrationDbContext).Assembly);
	}
}
