using FormPlatform.Identity.Domain.Sessions;
using FormPlatform.Identity.Domain.Users;
using FormPlatform.Identity.Infrastructure.Persistence;
using FormPlatform.Migrations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FormPlatform.Identity.UnitTests;

public sealed class AuthenticationSessionStoreSqlServerTests
{
	[SqlServerFact]
	public async Task Refresh_token_rotation_retains_history_and_detects_reuse()
	{
		var serverConnection = GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(serverConnection));

		var databaseName = $"FormPlatformIdentity_{Guid.NewGuid():N}";
		var connection = new SqlConnectionStringBuilder(serverConnection!)
		{
			InitialCatalog = databaseName,
			TrustServerCertificate = true
		}.ConnectionString;
		var nowUtc = DateTime.UtcNow;

		try
		{
			await CreateEmptyDatabaseAsync(connection);
			DatabaseMigrator.MigrateUp(
				connection,
				"FormPlatform.Migrations.Identity",
				DatabaseProvider.SqlServer);

			await using var context = CreateContext(connection);

			var user = PlatformUser.Create(
				PlatformPhoneNumber.Create("9172033053"),
				PlatformEmailAddress.Create("refresh-test@example.test"),
				nowUtc);
			await context.PlatformUsers.AddAsync(user);
			await context.SaveChangesAsync();

			var session = AuthenticationSession.Create(user.Id, nowUtc, nowUtc.AddDays(40));
			var store = new EfAuthenticationSessionStore(context);
			await store.AddAsync(session, CancellationToken.None);
			var firstHash = "first-refresh-token-hash";
			var secondHash = "second-refresh-token-hash";
			var thirdHash = "third-refresh-token-hash";
			var firstExpiry = nowUtc.AddDays(30);
			var secondExpiry = nowUtc.AddDays(31);
			var thirdExpiry = nowUtc.AddDays(32);

			Assert.True(await store.SetScopeAndRefreshTokenAsync(
				session.Id,
				Guid.NewGuid(),
				"TenantAdmin",
				false,
				firstHash,
				nowUtc,
				firstExpiry,
				CancellationToken.None));
			Assert.True(await store.RotateRefreshTokenAsync(
				session.Id,
				firstHash,
				secondHash,
				secondExpiry,
				nowUtc.AddMinutes(1),
				CancellationToken.None));
			Assert.True(await store.RotateRefreshTokenAsync(
				session.Id,
				secondHash,
				thirdHash,
				thirdExpiry,
				nowUtc.AddMinutes(2),
				CancellationToken.None));

			var reused = await store.FindByRefreshTokenHashAsync(
				firstHash,
				nowUtc.AddMinutes(3),
				CancellationToken.None);
			var active = await store.FindByRefreshTokenHashAsync(
				thirdHash,
				nowUtc.AddMinutes(3),
				CancellationToken.None);

			Assert.NotNull(reused);
			Assert.True(reused.IsRefreshTokenReused);
			Assert.NotNull(active);
			Assert.False(active.IsRefreshTokenReused);

			await store.RevokeAsync(session.Id, nowUtc.AddMinutes(3), CancellationToken.None);

			var refreshTokens = await context
				.Set<AuthenticationRefreshTokenRecord>()
				.AsNoTracking()
				.ToListAsync();
			Assert.Equal(3, refreshTokens.Count);
			Assert.All(refreshTokens, token => Assert.NotNull(token.RevokedAtUtc));
		}
		finally
		{
			await using var cleanup = CreateContext(connection);
			await cleanup.Database.EnsureDeletedAsync();
		}
	}

	private static async Task CreateEmptyDatabaseAsync(string connection)
	{
		var target = new SqlConnectionStringBuilder(connection);
		var databaseName = target.InitialCatalog;
		target.InitialCatalog = "master";

		await using var sqlConnection = new SqlConnection(target.ConnectionString);
		await sqlConnection.OpenAsync();
		await using var command = new SqlCommand(
			$"CREATE DATABASE [{databaseName}]",
			sqlConnection);
		await command.ExecuteNonQueryAsync();
	}

	private static string? GetConnectionString()
	{
		return Environment.GetEnvironmentVariable("FORM_PLATFORM_SQL_CONNECTION")
			?? Environment.GetEnvironmentVariable("FORMPLATFORM_SQLSERVER");
	}

	private static IdentityDbContext CreateContext(string connection)
	{
		var options = new DbContextOptionsBuilder<IdentityDbContext>()
			.UseSqlServer(connection)
			.Options;
		return new IdentityDbContext(options);
	}
}

public sealed class SqlServerFactAttribute : FactAttribute
{
	public SqlServerFactAttribute()
	{
		if (string.IsNullOrWhiteSpace(GetConnectionString()) == true
			&& string.Equals(
				Environment.GetEnvironmentVariable("CI"),
				"true",
				StringComparison.OrdinalIgnoreCase) == false)
		{
			Skip = "Set FORM_PLATFORM_SQL_CONNECTION or FORMPLATFORM_SQLSERVER to run SQL Server persistence tests.";
		}
	}

	private static string? GetConnectionString()
	{
		return Environment.GetEnvironmentVariable("FORM_PLATFORM_SQL_CONNECTION")
			?? Environment.GetEnvironmentVariable("FORMPLATFORM_SQLSERVER");
	}
}
