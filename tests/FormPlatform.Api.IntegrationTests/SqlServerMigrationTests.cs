using FluentMigrator.Runner;
using FormPlatform.Migrations;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

public sealed class SqlServerMigrationTests
{
	private static readonly long[] ExpectedVersions =
	[
		20261122111702,
		20261210094755,
		20261210101129,
		20261210150248,
		20261210182603,
		20261211095742
	];

	[SqlServerFact]
	public async Task All_fluent_migrations_apply_and_roll_back_on_empty_sql_server_database()
	{
		var serverConnection = SqlServerTestConnection.GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(serverConnection));

		var databaseName = $"FormPlatformMigrations_{Guid.NewGuid():N}";
		var connection = new SqlConnectionStringBuilder(serverConnection!)
		{
			InitialCatalog = databaseName,
			TrustServerCertificate = true
		}.ConnectionString;

		try
		{
			await SqlServerTestConnection.CreateEmptyDatabaseAsync(connection);

			MigrateUp(connection);

			var appliedVersions = await GetAppliedVersionsAsync(connection);
			Assert.Equal(ExpectedVersions, appliedVersions);

			MigrateUp(connection);

			appliedVersions = await GetAppliedVersionsAsync(connection);
			Assert.Equal(ExpectedVersions, appliedVersions);

			RollbackAll(connection);

			var remainingVersions = await GetAppliedVersionsAsync(connection);
			Assert.Empty(remainingVersions);
			Assert.Equal(
				0,
				await CountModuleTablesAsync(connection));

			MigrateUp(connection);

			appliedVersions = await GetAppliedVersionsAsync(connection);
			Assert.Equal(ExpectedVersions, appliedVersions);
		}
		finally
		{
			await DropDatabaseAsync(connection, databaseName);
		}
	}

	private static void MigrateUp(string connection)
	{
		using var serviceProvider = DatabaseMigrator.CreateServiceProvider(
			connection,
			null,
			DatabaseProvider.SqlServer);
		using var scope = serviceProvider.CreateScope();
		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

		runner.MigrateUp();
	}

	private static void RollbackAll(string connection)
	{
		using var serviceProvider = DatabaseMigrator.CreateServiceProvider(
			connection,
			null,
			DatabaseProvider.SqlServer);
		using var scope = serviceProvider.CreateScope();
		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

		runner.Rollback(ExpectedVersions.Length);
	}

	private static async Task<long[]> GetAppliedVersionsAsync(string connection)
	{
		var versions = new List<long>();

		await using var sqlConnection = new SqlConnection(connection);
		await sqlConnection.OpenAsync();

		await using var existsCommand = new SqlCommand(
			"SELECT CASE WHEN OBJECT_ID(N'dbo.VersionInfo') IS NULL THEN 0 ELSE 1 END",
			sqlConnection);
		var versionTableExists = (int)(await existsCommand.ExecuteScalarAsync())!;

		if (versionTableExists == 0)
		{
			return versions.ToArray();
		}

		await using var command = new SqlCommand(
			"SELECT [Version] FROM [dbo].[VersionInfo] ORDER BY [Version]",
			sqlConnection);
		await using var reader = await command.ExecuteReaderAsync();

		while (await reader.ReadAsync() == true)
		{
			versions.Add(reader.GetInt64(0));
		}

		return versions.ToArray();
	}

	private static async Task<int> CountModuleTablesAsync(string connection)
	{
		await using var sqlConnection = new SqlConnection(connection);
		await sqlConnection.OpenAsync();
		await using var command = new SqlCommand(
			"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES " +
			"WHERE TABLE_TYPE = 'BASE TABLE' AND TABLE_NAME <> 'VersionInfo'",
			sqlConnection);

		var count = await command.ExecuteScalarAsync();

		return (int)count!;
	}

	private static async Task DropDatabaseAsync(
		string connection,
		string databaseName)
	{
		var builder = new SqlConnectionStringBuilder(connection)
		{
			InitialCatalog = "master"
		};

		await using var sqlConnection = new SqlConnection(builder.ConnectionString);
		await sqlConnection.OpenAsync();
		await using var command = new SqlCommand(
			$"IF DB_ID(N'{databaseName}') IS NOT NULL " +
			$"BEGIN ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
			$"DROP DATABASE [{databaseName}]; END",
			sqlConnection);
		await command.ExecuteNonQueryAsync();
	}
}
