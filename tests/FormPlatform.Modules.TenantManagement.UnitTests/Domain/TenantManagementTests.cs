using System.Text.Json;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.TenantManagement.Application.Tenants;
using FormPlatform.TenantManagement.Contracts.Memberships;
using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Xunit;

namespace FormPlatform.Modules.TenantManagement.UnitTests;

public sealed class TenantManagementTests
{
	private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	[Fact]
	public void Tenant_requires_code_and_name()
	{
		Assert.Throws<ArgumentException>(() => Tenant.Create(" ", "Tenant", Now));
		Assert.Throws<ArgumentException>(() => Tenant.Create("tenant", " ", Now));
	}

	[Fact]
	public void Creates_tenant_with_valid_data()
	{
		var tenant = Tenant.Create(" acme ", " Acme Inc ", Now);

		Assert.Equal("acme", tenant.Code);
		Assert.Equal("Acme Inc", tenant.Name);
		Assert.Equal(TenantStatus.Active, tenant.Status);
	}

	[Fact]
	public void Membership_requires_tenant_platform_user_and_valid_role()
	{
		Assert.Throws<ArgumentException>(() => TenantMembership.Create(
			Guid.Empty,
			Guid.NewGuid(),
			MembershipRole.TenantMember,
			Now));
		Assert.Throws<ArgumentException>(() => TenantMembership.Create(
			Guid.NewGuid(),
			Guid.Empty,
			MembershipRole.TenantMember,
			Now));
		Assert.Throws<ArgumentOutOfRangeException>(() => TenantMembership.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			(MembershipRole)99,
			Now));
	}

	[Fact]
	public void Membership_status_transitions_follow_invitation_and_access_lifecycle()
	{
		var membership = TenantMembership.CreateInvited(
			Guid.NewGuid(),
			Guid.NewGuid(),
			MembershipRole.TenantAdmin,
			Now);

		Assert.Equal(MembershipStatus.Invited, membership.Status);
		Assert.Throws<InvalidOperationException>(() => membership.Suspend());

		membership.Activate();
		membership.Suspend();
		Assert.Throws<InvalidOperationException>(() => membership.Suspend());

		membership.Reactivate();
		membership.Revoke();
		Assert.Throws<InvalidOperationException>(() => membership.Reactivate());
	}

	[Fact]
	public void Platform_admin_is_not_a_tenant_role()
	{
		Assert.Equal(PlatformRole.PlatformAdmin, Enum.Parse<PlatformRole>("PlatformAdmin"));
		Assert.DoesNotContain("PlatformAdmin", Enum.GetNames<TenantRole>());
		Assert.Equal(new[] { "TenantAdmin", "TenantMember" }, Enum.GetNames<TenantRole>());
	}

	[Fact]
	public void Membership_contract_round_trips_user_tenant_role_and_status()
	{
		var dto = new TenantMembershipDto(
			Guid.NewGuid(),
			Guid.NewGuid(),
			Guid.NewGuid(),
			TenantMembershipStatus.Active,
			TenantRole.TenantAdmin,
			Now,
			"acme",
			"Acme Inc");
		var json = JsonSerializer.Serialize(dto);
		var restored = JsonSerializer.Deserialize<TenantMembershipDto>(json);

		Assert.NotNull(restored);
		Assert.Equal(dto.MembershipId, restored.MembershipId);
		Assert.Equal(dto.TenantId, restored.TenantId);
		Assert.Equal(dto.PlatformUserId, restored.PlatformUserId);
		Assert.Equal(TenantMembershipStatus.Active, restored.Status);
		Assert.Equal(TenantRole.TenantAdmin, restored.Role);
		Assert.Contains("\"platformUserId\"", json);
	}

	[Fact]
	public void Membership_query_contract_distinguishes_active_from_inactive_access()
	{
		var active = new TenantMembershipCheckResult(
			TenantMembershipAccessStatus.Active,
			TenantRole.TenantMember);
		var inactive = new TenantMembershipCheckResult(
			TenantMembershipAccessStatus.Inactive,
			null);

		Assert.Equal(TenantRole.TenantMember, active.Role);
		Assert.Equal(TenantMembershipAccessStatus.Inactive, inactive.Status);
		Assert.Null(inactive.Role);
	}

	[Fact]
	public void Tenant_management_domain_does_not_depend_on_identity()
	{
		var references = typeof(TenantMembership).Assembly.GetReferencedAssemblies();

		Assert.DoesNotContain(
			references,
			assembly => assembly.Name!.Contains("Identity", StringComparison.Ordinal));
	}

	[Fact]
	public void Tenant_management_application_depends_on_identity_contracts_not_identity_implementation()
	{
		var references = typeof(FormPlatform.TenantManagement.Application.Tenants.ITenantAccessService)
			.Assembly
			.GetReferencedAssemblies();

		Assert.Contains(
			references,
			assembly => assembly.Name == "FormPlatform.Identity.Contracts");
		Assert.DoesNotContain(
			references,
			assembly => assembly.Name == "FormPlatform.Identity.Domain");
		Assert.DoesNotContain(
			references,
			assembly => assembly.Name == "FormPlatform.Identity.Application");
	}
}
