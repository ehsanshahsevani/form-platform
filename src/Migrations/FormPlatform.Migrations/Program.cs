using Microsoft.Extensions.Configuration;
using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace FormPlatform.Migrations;

public static class Program
{
	public static void Main()
	{
		Serilog.Debugging.SelfLog.Enable(TextWriter.Synchronized(Console.Error));
		var configuration = new ConfigurationBuilder()
			.SetBasePath(AppContext.BaseDirectory)
			.AddJsonFile("appsettings.json", optional: false)
			.AddEnvironmentVariables()
			.Build();
		var seqApiKey = configuration["SEQ_API_KEY"];
		if (string.IsNullOrWhiteSpace(seqApiKey) == false)
		{
			configuration["Serilog:WriteTo:1:Args:apiKey"] = seqApiKey;
		}

		Log.Logger = new LoggerConfiguration()
			.ReadFrom.Configuration(configuration)
			.CreateLogger();

		try
		{
			Log.Information("Database migration process started");
			var connectionString = ConnectionStringResolver.Resolve();
			PostgreSqlDatabaseBootstrapper.EnsureCreated(connectionString);

			using var serviceProvider =
				DatabaseMigrator.CreateServiceProvider(connectionString);

			using var scope = serviceProvider.CreateScope();

			var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

			runner.MigrateUp();
			Log.Information("All FluentMigrator migrations applied successfully");
		}
		catch (Exception exception)
		{
			Log.Fatal(exception, "Database migration process failed");
			throw;
		}
		finally
		{
			Log.CloseAndFlush();
		}
	}
}
