using FormPlatform.Domain.Abstractions;

namespace FormPlatform.TenantManagement.Domain.Memberships;

public sealed class TenantMembership : Entity<Guid>
{
	private TenantMembership(
		Guid id,
		Guid tenantId,
		Guid platformUserId,
		MembershipRole role,
		MembershipStatus status,
		DateTime createdAtUtc) : base(id)
	{
		TenantId = tenantId;
		PlatformUserId = platformUserId;
		Role = role;
		Status = status;
		CreatedAtUtc = createdAtUtc;
	}

	private TenantMembership() : base(Guid.Empty)
	{
	}

	public Guid TenantId { get; private set; }
	public Guid PlatformUserId { get; private set; }
	public MembershipStatus Status { get; private set; }
	public MembershipRole Role { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }

	public static TenantMembership Create(
		Guid tenantId,
		Guid platformUserId,
		MembershipRole role,
		DateTime createdAtUtc)
	{
		if (tenantId == Guid.Empty)
		{
			throw new ArgumentException("Tenant ID must be non-empty.", nameof(tenantId));
		}

		if (platformUserId == Guid.Empty)
		{
			throw new ArgumentException("Platform user ID must be non-empty.", nameof(platformUserId));
		}

		if (Enum.IsDefined(role) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(role));
		}

		return new TenantMembership(
			Guid.NewGuid(),
			tenantId,
			platformUserId,
			role,
			MembershipStatus.Active,
			createdAtUtc);
	}

	public static TenantMembership CreateInvited(
		Guid tenantId,
		Guid platformUserId,
		MembershipRole role,
		DateTime createdAtUtc)
	{
		if (tenantId == Guid.Empty)
		{
			throw new ArgumentException("Tenant ID must be non-empty.", nameof(tenantId));
		}

		if (platformUserId == Guid.Empty)
		{
			throw new ArgumentException("Platform user ID must be non-empty.", nameof(platformUserId));
		}

		if (Enum.IsDefined(role) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(role));
		}

		return new TenantMembership(
			Guid.NewGuid(),
			tenantId,
			platformUserId,
			role,
			MembershipStatus.Invited,
			createdAtUtc);
	}

	public void Activate()
	{
		if (Status != MembershipStatus.Invited)
		{
			throw new InvalidOperationException("Only invited membership can be activated.");
		}

		Status = MembershipStatus.Active;
	}

	public void Suspend()
	{
		if (Status != MembershipStatus.Active)
		{
			throw new InvalidOperationException("Only active membership can be suspended.");
		}

		Status = MembershipStatus.Suspended;
	}

	public void Reactivate()
	{
		if (Status != MembershipStatus.Suspended)
		{
			throw new InvalidOperationException("Only suspended membership can be reactivated.");
		}

		Status = MembershipStatus.Active;
	}

	public void Revoke()
	{
		if (Status == MembershipStatus.Revoked)
		{
			throw new InvalidOperationException("Membership is already revoked.");
		}

		Status = MembershipStatus.Revoked;
	}

	public void ChangeRole(MembershipRole role)
	{
		if (Enum.IsDefined(role) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(role));
		}

		if (Status == MembershipStatus.Revoked)
		{
			throw new InvalidOperationException("A revoked membership role cannot be changed.");
		}

		Role = role;
	}

	public void EnsureTenantAdministrator()
	{
		ChangeRole(MembershipRole.TenantAdmin);
		if (Status == MembershipStatus.Suspended)
		{
			Reactivate();
		}
	}
}
