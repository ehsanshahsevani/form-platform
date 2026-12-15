using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FormPlatform.Integration.Infrastructure.Persistence;

public sealed class IntegrationDbContextFactory : IDesignTimeDbContextFactory<IntegrationDbContext>
{
	public IntegrationDbContext CreateDbContext(string[] args)
	{
		var connectionString = Environment.GetEnvironmentVariable("FORM_PLATFORM_POSTGRES_CONNECTION")
			?? "Host=localhost;Port=5432;Database=form_platform_design_time;Username=postgres;Password=postgres";
		var optionsBuilder = new DbContextOptionsBuilder<IntegrationDbContext>();
		optionsBuilder.UseNpgsql(connectionString);

		return new IntegrationDbContext(optionsBuilder.Options);
	}
}
