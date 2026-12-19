using System.Reflection;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace FormPlatform.Migrations;

public static class DatabaseMigrator
{
	public static ServiceProvider CreateServiceProvider(
		string connectionString,
		string? namespaceFilter = null)
	{
		var services = new ServiceCollection();

		services
			.AddFluentMigratorCore()
			.ConfigureRunner(
				builder =>
				{
					builder.AddPostgres();

					builder
						.WithGlobalConnectionString(connectionString)
						.ScanIn(Assembly.GetExecutingAssembly())
						.For
						.Migrations();
				})
			.AddLogging(
				builder =>
				{
					builder.ClearProviders();
					builder.AddSerilog(Log.Logger, dispose: false);
				});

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
		string? namespaceFilter = null)
	{
		using var serviceProvider = CreateServiceProvider(
			connectionString,
			namespaceFilter);
		using var scope = serviceProvider.CreateScope();
		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

		runner.MigrateUp();
	}
}
