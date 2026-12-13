using Microsoft.Data.SqlClient;

namespace FormPlatform.Migrations;

public static class DatabaseCreator
{
	public static void EnsureDatabaseExists(string connectionString)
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
}
