using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FormPlatform.Integration.Infrastructure.Persistence;

public sealed class IntegrationDbContextFactory : IDesignTimeDbContextFactory<IntegrationDbContext>
{
	public IntegrationDbContext CreateDbContext(string[] args)
	{
		var databaseProvider = Environment.GetEnvironmentVariable("FORMPLATFORM_DATABASE_PROVIDER")
			?? Environment.GetEnvironmentVariable("Database__Provider")
			?? "PostgreSql";
		var isSqlServer = string.Equals(
			databaseProvider,
			"SqlServer",
			StringComparison.OrdinalIgnoreCase) == true;
		var connectionString = Environment.GetEnvironmentVariable("FORM_PLATFORM_SQL_CONNECTION")
			?? (isSqlServer == true
				? "Server=localhost;Database=FormPlatformDesignTime;Integrated Security=True;TrustServerCertificate=True"
				: "Host=localhost;Port=5432;Database=form_platform_design_time;Username=postgres;Password=postgres");
		var optionsBuilder = new DbContextOptionsBuilder<IntegrationDbContext>();

		if (isSqlServer == true)
		{
			optionsBuilder.UseSqlServer(connectionString);
		}
		else
		{
			optionsBuilder.UseNpgsql(connectionString);
		}

		return new IntegrationDbContext(optionsBuilder.Options);
	}
}
