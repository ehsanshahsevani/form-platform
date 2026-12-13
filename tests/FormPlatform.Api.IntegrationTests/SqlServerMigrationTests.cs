using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Identity.Infrastructure.Persistence;
using FormPlatform.Integration.Infrastructure.Persistence;
using FormPlatform.Modules.Forms.Infrastructure.Persistence;
using FormPlatform.TenantManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

public sealed class SqlServerMigrationTests
{
	[SqlServerFact]
	public async Task All_module_migrations_apply_to_empty_sql_server_databases()
	{
		var tenantId = Guid.NewGuid();
		await VerifyMigrationsAsync(
			connection => new IdentityDbContext(CreateOptions<IdentityDbContext>(connection)),
			CancellationToken.None);
		await VerifyMigrationsAsync(
			connection => new TenantManagementDbContext(CreateOptions<TenantManagementDbContext>(connection)),
			CancellationToken.None);
		await VerifyMigrationsAsync(
			connection => new IntegrationDbContext(CreateOptions<IntegrationDbContext>(connection)),
			CancellationToken.None);
		await VerifyMigrationsAsync(
			connection => new FormDbContext(
				CreateOptions<FormDbContext>(connection),
				new TestTenantContext(tenantId)),
			CancellationToken.None);
	}

	private static async Task VerifyMigrationsAsync<TContext>(
		Func<string, TContext> createContext,
		CancellationToken cancellationToken)
		where TContext : DbContext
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
			await using var context = createContext(connection);
			var expectedMigrations = context.Database.GetMigrations().ToArray();
			Assert.NotEmpty(expectedMigrations);
			await context.Database.MigrateAsync(
				expectedMigrations[0],
				cancellationToken);
			var initialMigration = await context.Database
				.GetAppliedMigrationsAsync(cancellationToken);
			Assert.Single(initialMigration);

			await context.Database.MigrateAsync(cancellationToken);
			var appliedMigrations = await context.Database
				.GetAppliedMigrationsAsync(cancellationToken);

			Assert.Equal(expectedMigrations, appliedMigrations);
		}
		finally
		{
			await using var cleanupContext = createContext(connection);
			await cleanupContext.Database.EnsureDeletedAsync(cancellationToken);
		}
	}

	private static DbContextOptions<TContext> CreateOptions<TContext>(string connection)
		where TContext : DbContext
	{
		return new DbContextOptionsBuilder<TContext>()
			.UseSqlServer(connection)
			.Options;
	}

	private sealed class TestTenantContext(Guid tenantId) : ITenantContext
	{
		public Guid TenantId { get; } = tenantId;
		public Guid? UserId { get; } = null;
		public bool IsResolved { get; } = true;
		public TenantResolutionSource Source { get; } = TenantResolutionSource.AuthenticatedClaim;
	}
}
