using FluentMigrator.Runner;
using FormPlatform.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class PostgreSqlMigrationTests
{
	private static readonly long[] ExpectedVersions =
	[
		20261122111702,
		20261210094755,
		20261210101129,
		20261210150248,
		20261210182603,
		20261211095742,
		20261215140000
	];

	[PostgreSqlFact]
	public void Fluent_migrations_apply_and_roll_back_on_postgresql()
	{
		var connection = PostgreSqlTestConnection.GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(connection));

		MigrateUp(connection!);
		Assert.Equal(ExpectedVersions, GetAppliedVersions(connection!));

		MigrateUp(connection!);
		Assert.Equal(ExpectedVersions, GetAppliedVersions(connection!));

		RollbackAll(connection!);
		Assert.Empty(GetAppliedVersions(connection!));

		MigrateUp(connection!);
		Assert.Equal(ExpectedVersions, GetAppliedVersions(connection!));
	}

	private static void MigrateUp(string connection)
	{
		using var serviceProvider = DatabaseMigrator.CreateServiceProvider(connection);
		using var scope = serviceProvider.CreateScope();
		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
		runner.MigrateUp();
	}

	private static void RollbackAll(string connection)
	{
		using var serviceProvider = DatabaseMigrator.CreateServiceProvider(connection);
		using var scope = serviceProvider.CreateScope();
		var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
		runner.Rollback(ExpectedVersions.Length);
	}

	private static long[] GetAppliedVersions(string connection)
	{
		using var serviceProvider = DatabaseMigrator.CreateServiceProvider(connection);
		using var scope = serviceProvider.CreateScope();
		var versionLoader = scope.ServiceProvider.GetRequiredService<IVersionLoader>();
		versionLoader.LoadVersionInfo();
		return versionLoader.VersionInfo.AppliedMigrations().ToArray();
	}
}
