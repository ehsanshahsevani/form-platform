using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.Migrations;

public static class Program
{
	public static void Main()
	{
		var connectionString = ConnectionStringResolver.Resolve();
		var provider = DatabaseProviderResolver.Resolve();

		DatabaseCreator.EnsureDatabaseExists(
			connectionString,
			provider);

		using var serviceProvider = DatabaseMigrator.CreateServiceProvider(
			connectionString,
			null,
			provider);
		using var scope = serviceProvider.CreateScope();
		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

		runner.MigrateUp();

		Console.WriteLine("All FluentMigrator migrations applied successfully.");
	}
}
