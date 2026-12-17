using FormPlatform.Migrations;
using FormPlatform.TenantManagement.Application.Tenants;
using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using FormPlatform.TenantManagement.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FormPlatform.Modules.TenantManagement.IntegrationTests.Infrastructure;

[CollectionDefinition("TenantManagement PostgreSQL integration", DisableParallelization = true)]
public sealed class TenantManagementPostgreSqlIntegrationCollection
{
}

[Collection("TenantManagement PostgreSQL integration")]
public sealed class TenantAdministrationRepositoryPostgreSqlTests
{
	[TenantManagementPostgreSqlFact]
	public async Task Memberships_are_persisted_and_listed_only_for_the_requested_tenant()
	{
		var connectionString = GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(connectionString));
		DatabaseMigrator.MigrateUp(connectionString!, "FormPlatform.Migrations.TenantManagement");

		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ConnectionStrings:TenantManagement"] = connectionString
			})
			.Build();
		var services = new ServiceCollection();
		services.AddTenantManagementInfrastructure(configuration);
		await using var serviceProvider = services.BuildServiceProvider();
		await using var scope = serviceProvider.CreateAsyncScope();
		var repository = scope.ServiceProvider.GetRequiredService<ITenantAdministrationRepository>();
		var now = DateTime.UtcNow;
		var firstTenant = Tenant.Create($"tenant-{Guid.NewGuid():N}", "First tenant", now);
		var secondTenant = Tenant.Create($"tenant-{Guid.NewGuid():N}", "Second tenant", now);
		var firstMembership = TenantMembership.Create(
			firstTenant.Id,
			Guid.NewGuid(),
			MembershipRole.TenantAdmin,
			now);
		var secondMembership = TenantMembership.Create(
			secondTenant.Id,
			Guid.NewGuid(),
			MembershipRole.TenantMember,
			now);

		await repository.AddTenantAsync(firstTenant, CancellationToken.None);
		await repository.AddTenantAsync(secondTenant, CancellationToken.None);
		await repository.AddMembershipAsync(firstMembership, CancellationToken.None);
		await repository.AddMembershipAsync(secondMembership, CancellationToken.None);
		await repository.SaveChangesAsync(CancellationToken.None);

		var memberships = await repository.ListMembershipsAsync(firstTenant.Id, CancellationToken.None);

		var persistedTenant = await repository.FindTenantAsync(firstTenant.Id, CancellationToken.None);
		Assert.NotNull(persistedTenant);
		Assert.Equal(firstTenant.Code, persistedTenant.Code);
		var membership = Assert.Single(memberships);
		Assert.Equal(firstMembership.Id, membership.Id);
		Assert.Equal(MembershipRole.TenantAdmin, membership.Role);
		Assert.Equal(firstTenant.Id, membership.TenantId);
	}

	private static string? GetConnectionString()
	{
		return Environment.GetEnvironmentVariable("FORM_PLATFORM_POSTGRES_CONNECTION");
	}
}

public sealed class TenantManagementPostgreSqlFactAttribute : FactAttribute
{
	public TenantManagementPostgreSqlFactAttribute()
	{
		if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FORM_PLATFORM_POSTGRES_CONNECTION")) == true
			&& string.Equals(
				Environment.GetEnvironmentVariable("CI"),
				"true",
				StringComparison.OrdinalIgnoreCase) == false)
		{
			Skip = "Set FORM_PLATFORM_POSTGRES_CONNECTION to run TenantManagement PostgreSQL integration tests.";
		}
	}
}
