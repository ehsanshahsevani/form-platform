using System.Reflection;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FormPlatform.Migrations;

public static class DatabaseMigrator
{
	public static ServiceProvider CreateServiceProvider(
		string connectionString,
		string? namespaceFilter = null,
		DatabaseProvider provider = DatabaseProvider.PostgreSql)
	{
		MigrationSql.Current = provider;

		var services = new ServiceCollection();

		services
			.AddFluentMigratorCore()
			.ConfigureRunner(
				builder =>
				{
					if (provider == DatabaseProvider.SqlServer)
					{
						builder.AddSqlServer();
					}
					else
					{
						builder.AddPostgres();
					}

					builder
						.WithGlobalConnectionString(connectionString)
						.ScanIn(Assembly.GetExecutingAssembly())
						.For
						.Migrations();
				})
			.AddLogging(
				builder => builder.AddFluentMigratorConsole());

		services.Configure<TypeFilterOptions>(
			options =>
			{
				options.Namespace = string.IsNullOrWhiteSpace(namespaceFilter) == true
					? "FormPlatform.Migrations"
					: namespaceFilter;
				options.NestedNamespaces = true;
			});

		return services.BuildServiceProvider(validateScopes: false);
	}

	public static void MigrateUp(
		string connectionString,
		string? namespaceFilter = null,
		DatabaseProvider provider = DatabaseProvider.PostgreSql)
	{
		DatabaseCreator.EnsureDatabaseExists(
			connectionString,
			provider);

		using var serviceProvider = CreateServiceProvider(
			connectionString,
			namespaceFilter,
			provider);
		using var scope = serviceProvider.CreateScope();
		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

		runner.MigrateUp();
	}
}
