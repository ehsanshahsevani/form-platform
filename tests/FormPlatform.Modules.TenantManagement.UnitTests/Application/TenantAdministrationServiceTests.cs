using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.TenantManagement.Application.Tenants;
using FormPlatform.TenantManagement.Contracts.Common;
using FormPlatform.TenantManagement.Contracts.Tenants;
using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FormPlatform.Modules.TenantManagement.UnitTests;

public sealed class TenantAdministrationServiceTests
{
	private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	[Fact]
	public async Task Platform_admin_can_create_tenant_and_become_its_first_admin()
	{
		var platformAdminId = Guid.NewGuid();
		var repository = new FakeTenantAdministrationRepository();
		var service = CreateService(repository, platformAdminId);

		var result = await service.CreateTenantAsync(
			platformAdminId,
			new CreateTenantRequest("acme", "Acme"),
			CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.Single(repository.Tenants);
		Assert.Single(repository.Memberships);
		Assert.Equal(result.Value.TenantId, repository.Memberships[0].TenantId);
		Assert.Equal(platformAdminId, repository.Memberships[0].PlatformUserId);
		Assert.Equal(MembershipRole.TenantAdmin, repository.Memberships[0].Role);
		Assert.Equal(MembershipStatus.Active, repository.Memberships[0].Status);
		Assert.Equal(Now, repository.Tenants[0].CreatedAtUtc);
		Assert.Equal(Now, repository.Memberships[0].CreatedAtUtc);
	}

	[Fact]
	public async Task Non_platform_admin_cannot_create_tenant()
	{
		var userId = Guid.NewGuid();
		var repository = new FakeTenantAdministrationRepository();
		var service = CreateService(repository, Guid.NewGuid());

		var result = await service.CreateTenantAsync(
			userId,
			new CreateTenantRequest("acme", "Acme"),
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(TenantManagementErrorCodes.PlatformAdminRequired, result.Error?.Code);
		Assert.Empty(repository.Tenants);
	}

	[Fact]
	public async Task Tenant_admin_cannot_change_membership_outside_current_tenant()
	{
		var tenantId = Guid.NewGuid();
		var otherTenantId = Guid.NewGuid();
		var membership = TenantMembership.Create(
			otherTenantId,
			Guid.NewGuid(),
			MembershipRole.TenantMember,
			Now);
		var repository = new FakeTenantAdministrationRepository
		{
			Membership = membership
		};
		var service = CreateService(repository, Guid.NewGuid());

		var result = await service.ChangeMemberRoleAsync(
			tenantId,
			membership.Id,
			nameof(MembershipRole.TenantAdmin),
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(TenantManagementErrorCodes.NotFound, result.Error?.Code);
		Assert.Equal(MembershipRole.TenantMember, membership.Role);
	}

	[Fact]
	public async Task Tenant_admin_can_read_membership_details_in_their_tenant()
	{
		var tenantId = Guid.NewGuid();
		var platformUserId = Guid.NewGuid();
		var membership = TenantMembership.Create(
			tenantId,
			platformUserId,
			MembershipRole.TenantMember,
			Now);
		var repository = new FakeTenantAdministrationRepository
		{
			Membership = membership
		};
		var user = new PlatformUserDirectoryEntry(platformUserId, "9172033053", "Active");
		var service = new TenantAdministrationService(
			repository,
			new FakePlatformUserDirectory(user),
			new FakePlatformRoleReader(Guid.NewGuid()),
			new FixedClock(),
			NullLogger<TenantAdministrationService>.Instance);

		var result = await service.GetMemberAsync(
			tenantId,
			membership.Id,
			CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.Equal(membership.Id, result.Value.MembershipId);
		Assert.Equal(platformUserId, result.Value.PlatformUserId);
		Assert.Equal("9172033053", result.Value.PhoneNumber);
	}

	[Fact]
	public async Task Tenant_admin_cannot_read_membership_details_from_another_tenant()
	{
		var tenantId = Guid.NewGuid();
		var otherTenantId = Guid.NewGuid();
		var membership = TenantMembership.Create(
			otherTenantId,
			Guid.NewGuid(),
			MembershipRole.TenantMember,
			Now);
		var repository = new FakeTenantAdministrationRepository
		{
			Membership = membership
		};
		var service = CreateService(repository, Guid.NewGuid());

		var result = await service.GetMemberAsync(
			tenantId,
			membership.Id,
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(TenantManagementErrorCodes.NotFound, result.Error?.Code);
	}

	private static TenantAdministrationService CreateService(
		FakeTenantAdministrationRepository repository,
		Guid platformAdminId)
	{
		return new TenantAdministrationService(
			repository,
			new FakePlatformUserDirectory(),
			new FakePlatformRoleReader(platformAdminId),
			new FixedClock(),
			NullLogger<TenantAdministrationService>.Instance);
	}

	private sealed class FixedClock : IClock
	{
		public DateTime UtcNow
		{
			get
			{
				return Now;
			}
		}
	}

	private sealed class FakeTenantAdministrationRepository : ITenantAdministrationRepository
	{
		public List<Tenant> Tenants { get; } = [];
		public List<TenantMembership> Memberships { get; } = [];
		public TenantMembership? Membership { get; init; }

		public Task AddTenantAsync(Tenant tenant, CancellationToken cancellationToken)
		{
			Tenants.Add(tenant);
			return Task.CompletedTask;
		}

		public Task AddMembershipAsync(TenantMembership membership, CancellationToken cancellationToken)
		{
			Memberships.Add(membership);
			return Task.CompletedTask;
		}

		public Task<Tenant?> FindTenantAsync(Guid tenantId, CancellationToken cancellationToken)
		{
			return Task.FromResult(Tenants.SingleOrDefault(tenant => tenant.Id == tenantId));
		}

		public Task<IReadOnlyList<Tenant>> ListTenantsAsync(CancellationToken cancellationToken)
		{
			return Task.FromResult<IReadOnlyList<Tenant>>(Tenants);
		}

		public Task<TenantMembership?> FindMembershipAsync(
			Guid tenantId,
			Guid platformUserId,
			CancellationToken cancellationToken)
		{
			var result = Memberships
				.Concat(Membership is null ? [] : [Membership])
				.SingleOrDefault(item => item.TenantId == tenantId && item.PlatformUserId == platformUserId);
			return Task.FromResult(result);
		}

		public Task<TenantMembership?> FindMembershipByIdAsync(
			Guid tenantId,
			Guid membershipId,
			CancellationToken cancellationToken)
		{
			var result = Memberships
				.Concat(Membership is null ? [] : [Membership])
				.SingleOrDefault(item => item.TenantId == tenantId && item.Id == membershipId);
			return Task.FromResult(result);
		}

		public Task<IReadOnlyList<TenantMembership>> ListMembershipsAsync(
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			IReadOnlyList<TenantMembership> result = Memberships
				.Where(membership => membership.TenantId == tenantId)
				.ToArray();
			return Task.FromResult(result);
		}

		public Task SaveChangesAsync(CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}

		public Task<bool> TenantCodeExistsAsync(string code, CancellationToken cancellationToken)
		{
			return Task.FromResult(Tenants.Any(tenant => tenant.Code == code));
		}

		public Task<int> CountActiveTenantAdminsAsync(Guid tenantId, CancellationToken cancellationToken)
		{
			var count = Memberships
				.Where(membership => membership.TenantId == tenantId)
				.Where(membership => membership.Role == MembershipRole.TenantAdmin)
				.Count(membership => membership.Status == MembershipStatus.Active);
			return Task.FromResult(count);
		}
	}

	private sealed class FakePlatformUserDirectory(PlatformUserDirectoryEntry? user = null) : IPlatformUserDirectory
	{
		public Task<PlatformUserDirectoryEntry?> FindByIdAsync(
			Guid platformUserId,
			CancellationToken cancellationToken)
		{
			return Task.FromResult(
				user?.PlatformUserId == platformUserId
					? user
					: null);
		}

		public Task<PlatformUserDirectoryEntry?> FindByPhoneNumberAsync(
			string phoneNumber,
			CancellationToken cancellationToken)
		{
			return Task.FromResult(
				user?.PhoneNumber == phoneNumber
					? user
				: null);
		}
	}

	private sealed class FakePlatformRoleReader(Guid platformAdminId) : IPlatformRoleReader
	{
		public Task<IReadOnlyCollection<PlatformRole>> ReadRolesAsync(
			Guid platformUserId,
			CancellationToken cancellationToken)
		{
			IReadOnlyCollection<PlatformRole> roles = platformUserId == platformAdminId
				? [PlatformRole.PlatformAdmin]
				: [];
			return Task.FromResult(roles);
		}
	}
}
