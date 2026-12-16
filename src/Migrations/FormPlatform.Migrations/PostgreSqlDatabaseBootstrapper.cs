using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Migrations;

internal static class PostgreSqlDatabaseBootstrapper
{
	public static void EnsureCreated(string connectionString)
	{
		var options = new DbContextOptionsBuilder<DatabaseBootstrapContext>()
			.UseNpgsql(connectionString)
			.Options;

		using var context = new DatabaseBootstrapContext(options);

		// This context intentionally has no entities. It creates only the database;
		// FluentMigrator remains responsible for the application schema.
		context.Database.EnsureCreated();
	}
}
