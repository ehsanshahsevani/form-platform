using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FormPlatform.Integration.Infrastructure.Persistence;

public sealed class IntegrationDbContextFactory : IDesignTimeDbContextFactory<IntegrationDbContext>
{
	public IntegrationDbContext CreateDbContext(string[] args)
	{
		var connectionString = Environment.GetEnvironmentVariable("FORM_PLATFORM_SQL_CONNECTION")
			?? "Server=localhost;Database=FormPlatformDesignTime;Integrated Security=True;TrustServerCertificate=True";
		var options = new DbContextOptionsBuilder<IntegrationDbContext>()
			.UseSqlServer(connectionString)
			.Options;
		return new IntegrationDbContext(options);
	}
}
