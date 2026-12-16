using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.Migrations;

public static class Program
{
	public static void Main()
	{
		var connectionString = ConnectionStringResolver.Resolve();
		PostgreSqlDatabaseBootstrapper.EnsureCreated(connectionString);

		using var serviceProvider =
			DatabaseMigrator.CreateServiceProvider(connectionString);

		using var scope = serviceProvider.CreateScope();

		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

		runner.MigrateUp();

		Console.WriteLine("All FluentMigrator migrations applied successfully.");
	}
}
