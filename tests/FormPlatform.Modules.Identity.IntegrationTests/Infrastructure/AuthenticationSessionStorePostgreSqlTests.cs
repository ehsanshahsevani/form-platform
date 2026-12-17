using FormPlatform.Identity.Domain.Sessions;
using FormPlatform.Identity.Domain.Users;
using FormPlatform.Identity.Infrastructure.Persistence;
using FormPlatform.Migrations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FormPlatform.Modules.Identity.IntegrationTests;

[CollectionDefinition("PostgreSQL integration", DisableParallelization = true)]
public sealed class PostgreSqlIntegrationCollection
{
}

[Collection("PostgreSQL integration")]
public sealed class AuthenticationSessionStorePostgreSqlTests
{
	[PostgreSqlFact]
	public async Task Refresh_token_rotation_retains_history_and_detects_reuse()
	{
		var serverConnection = GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(serverConnection));

		var connection = serverConnection!;
		var nowUtc = DateTime.UtcNow;

		{
			DatabaseMigrator.MigrateUp(
				connection,
				"FormPlatform.Migrations.Identity");

			await using var context = CreateContext(connection);

			var user = PlatformUser.Create(
				PlatformPhoneNumber.Create("9172033053"),
				PlatformEmailAddress.Create($"refresh-{Guid.NewGuid():N}@example.test"),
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
	}

	private static string? GetConnectionString()
	{
		return Environment.GetEnvironmentVariable("FORM_PLATFORM_POSTGRES_CONNECTION");
	}

	private static IdentityDbContext CreateContext(string connection)
	{
		var options = new DbContextOptionsBuilder<IdentityDbContext>()
			.UseNpgsql(connection)
			.Options;
		return new IdentityDbContext(options);
	}
}

public sealed class PostgreSqlFactAttribute : FactAttribute
{
	public PostgreSqlFactAttribute()
	{
		if (string.IsNullOrWhiteSpace(GetConnectionString()) == true
			&& string.Equals(
				Environment.GetEnvironmentVariable("CI"),
				"true",
				StringComparison.OrdinalIgnoreCase) == false)
		{
			Skip = "Set FORM_PLATFORM_POSTGRES_CONNECTION to run PostgreSQL persistence tests.";
		}
	}

	private static string? GetConnectionString()
	{
		return Environment.GetEnvironmentVariable("FORM_PLATFORM_POSTGRES_CONNECTION");
	}
}
