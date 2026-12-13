using Microsoft.Data.SqlClient;
using Npgsql;

namespace FormPlatform.Migrations;

public static class DatabaseCreator
{
	public static void EnsureDatabaseExists(
		string connectionString,
		DatabaseProvider provider)
	{
		if (provider == DatabaseProvider.SqlServer)
		{
			EnsureSqlServerDatabaseExists(connectionString);
		}
		else
		{
			EnsurePostgreSqlDatabaseExists(connectionString);
		}
	}

	private static void EnsureSqlServerDatabaseExists(string connectionString)
	{
		var target = new SqlConnectionStringBuilder(connectionString);
		var databaseName = target.InitialCatalog;

		if (string.IsNullOrWhiteSpace(databaseName) == true)
		{
			throw new InvalidOperationException(
				"The connection string must specify a database name (InitialCatalog) " +
				"so the database can be created if it does not exist.");
		}

		target.InitialCatalog = "master";

		using var connection = new SqlConnection(target.ConnectionString);
		connection.Open();

		var escapedLiteral = databaseName.Replace("'", "''");
		var escapedIdentifier = databaseName.Replace("]", "]]");

		using var command = new SqlCommand(
			$"IF DB_ID(N'{escapedLiteral}') IS NULL CREATE DATABASE [{escapedIdentifier}]",
			connection);
		command.ExecuteNonQuery();
	}

	private static void EnsurePostgreSqlDatabaseExists(string connectionString)
	{
		var target = new NpgsqlConnectionStringBuilder(connectionString);
		var databaseName = target.Database;

		if (string.IsNullOrWhiteSpace(databaseName) == true)
		{
			throw new InvalidOperationException(
				"The connection string must specify a database name (Database) " +
				"so the database can be created if it does not exist.");
		}

		target.Database = "postgres";

		using var connection = new NpgsqlConnection(target.ConnectionString);
		connection.Open();

		using var existsCommand = new NpgsqlCommand(
			"SELECT 1 FROM pg_database WHERE datname = @databaseName",
			connection);
		existsCommand.Parameters.AddWithValue("databaseName", databaseName);
		var exists = existsCommand.ExecuteScalar() != null;

		if (exists == false)
		{
			var escapedIdentifier = databaseName.Replace("\"", "\"\"");

			using var createCommand = new NpgsqlCommand(
				$"CREATE DATABASE \"{escapedIdentifier}\"",
				connection);
			createCommand.ExecuteNonQuery();
		}
	}
}
