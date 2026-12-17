using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Migrations;
using FormPlatform.Modules.Forms.Domain.Forms;
using FormPlatform.Modules.Forms.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FormPlatform.Modules.Forms.IntegrationTests.Infrastructure;

[CollectionDefinition("Forms PostgreSQL integration", DisableParallelization = true)]
public sealed class FormsPostgreSqlIntegrationCollection
{
}

[Collection("Forms PostgreSQL integration")]
public sealed class EfFormsRepositoryPostgreSqlTests
{
	[FormsPostgreSqlFact]
	public async Task Platform_form_can_be_resolved_by_namespace_and_location_from_postgresql()
	{
		var connectionString = GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(connectionString));
		DatabaseMigrator.MigrateUp(connectionString!, "FormPlatform.Migrations.Forms");

		var tenant = new TestTenantContext(Guid.NewGuid());
		await using var context = CreateContext(connectionString!, tenant);
		var repository = new EfFormsRepository(context, tenant);
		var form = Form.CreatePlatform(
			$"form-{Guid.NewGuid():N}",
			"PostgreSQL integration form",
			null,
			"integration-tests",
			$"location-{Guid.NewGuid():N}",
			DateTime.UtcNow);

		await repository.AddPlatformAsync(form, CancellationToken.None);
		await context.SaveChangesAsync();

		var resolved = await repository.GetPlatformByLocationAsync(
			form.Namespace!,
			form.LocationKey!,
			CancellationToken.None);

		Assert.NotNull(resolved);
		Assert.Equal(form.Id, resolved.Id);
		Assert.Null(resolved.TenantId);
	}

	[FormsPostgreSqlFact]
	public async Task Tenant_form_is_not_readable_through_a_different_tenant_context()
	{
		var connectionString = GetConnectionString();
		Assert.False(string.IsNullOrWhiteSpace(connectionString));
		DatabaseMigrator.MigrateUp(connectionString!, "FormPlatform.Migrations.Forms");

		var ownerTenant = new TestTenantContext(Guid.NewGuid());
		Guid formId;
		await using (var ownerContext = CreateContext(connectionString!, ownerTenant))
		{
			var repository = new EfFormsRepository(ownerContext, ownerTenant);
			var form = Form.Create(
				ownerTenant.TenantId,
				$"form-{Guid.NewGuid():N}",
				"Tenant integration form",
				null,
				FormStatus.Draft,
				DateTime.UtcNow);
			formId = form.Id;

			await repository.AddAsync(form, CancellationToken.None);
			await ownerContext.SaveChangesAsync();
		}

		var otherTenant = new TestTenantContext(Guid.NewGuid());
		await using var otherContext = CreateContext(connectionString!, otherTenant);
		var otherRepository = new EfFormsRepository(otherContext, otherTenant);

		var result = await otherRepository.GetAsync(formId, ownerTenant.TenantId, CancellationToken.None);

		Assert.Null(result);
	}

	private static string? GetConnectionString()
	{
		return Environment.GetEnvironmentVariable("FORM_PLATFORM_POSTGRES_CONNECTION");
	}

	private static FormDbContext CreateContext(string connectionString, ITenantContext tenant)
	{
		var options = new DbContextOptionsBuilder<FormDbContext>()
			.UseNpgsql(connectionString)
			.Options;
		return new FormDbContext(options, tenant);
	}

	private sealed class TestTenantContext(Guid tenantId) : ITenantContext
	{
		public Guid TenantId { get; } = tenantId;
		public Guid? UserId
		{
			get
			{
				return null;
			}
		}

		public bool IsResolved
		{
			get
			{
				return true;
			}
		}

		public TenantResolutionSource Source
		{
			get
			{
				return TenantResolutionSource.AuthenticatedClaim;
			}
		}
	}
}

public sealed class FormsPostgreSqlFactAttribute : FactAttribute
{
	public FormsPostgreSqlFactAttribute()
	{
		if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FORM_PLATFORM_POSTGRES_CONNECTION")) == true
			&& string.Equals(
				Environment.GetEnvironmentVariable("CI"),
				"true",
				StringComparison.OrdinalIgnoreCase) == false)
		{
			Skip = "Set FORM_PLATFORM_POSTGRES_CONNECTION to run Forms PostgreSQL integration tests.";
		}
	}
}
