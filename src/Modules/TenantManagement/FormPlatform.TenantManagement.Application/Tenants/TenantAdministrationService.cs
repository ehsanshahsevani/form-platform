using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.TenantManagement.Contracts.Common;
using FormPlatform.TenantManagement.Contracts.Tenants;
using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.Extensions.Logging;

namespace FormPlatform.TenantManagement.Application.Tenants;

public sealed class TenantAdministrationService : ITenantAdministrationService
{
	private readonly ITenantAdministrationRepository _repository;
	private readonly IPlatformUserDirectory _users;
	private readonly IPlatformRoleReader _platformRoles;
	private readonly IClock _clock;
	private readonly ILogger<TenantAdministrationService> _logger;

	public TenantAdministrationService(
		ITenantAdministrationRepository repository,
		IPlatformUserDirectory users,
		IPlatformRoleReader platformRoles,
		IClock clock,
		ILogger<TenantAdministrationService> logger)
	{
		_repository = repository;
		_users = users;
		_platformRoles = platformRoles;
		_clock = clock;
		_logger = logger;
	}

	public async Task<Result<TenantResponse>> CreateTenantAsync(
		Guid platformAdminId,
		CreateTenantRequest request,
		CancellationToken cancellationToken)
	{
		if (await IsPlatformAdminAsync(platformAdminId, cancellationToken) == false)
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.PlatformAdminRequired, "Platform Admin permission is required.");
		}

		if (request is null || string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.InvalidRequest, "Tenant code and name are required.");
		}

		var code = request.Code.Trim();
		if (await _repository.TenantCodeExistsAsync(code, cancellationToken) == true)
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.TenantCodeConflict, "The tenant code is already in use.");
		}

		var nowUtc = _clock.UtcNow;
		var tenant = Tenant.Create(code, request.Name, nowUtc);
		await _repository.AddTenantAsync(tenant, cancellationToken);
		await _repository.AddMembershipAsync(
			TenantMembership.Create(tenant.Id, platformAdminId, MembershipRole.TenantAdmin, nowUtc),
			cancellationToken);
		await _repository.SaveChangesAsync(cancellationToken);
		_logger.LogInformation(
			"Tenant created {TenantId} by {PlatformUserId}",
			tenant.Id,
			platformAdminId);
		return Result<TenantResponse>.Success(ToResponse(tenant));
	}

	public async Task<Result<IReadOnlyList<TenantResponse>>> ListTenantsAsync(
		Guid platformAdminId,
		CancellationToken cancellationToken)
	{
		if (await IsPlatformAdminAsync(platformAdminId, cancellationToken) == false)
		{
			return Failure<IReadOnlyList<TenantResponse>>(TenantManagementErrorCodes.PlatformAdminRequired, "Platform Admin permission is required.");
		}

		var tenants = await _repository.ListTenantsAsync(cancellationToken);
		return Result<IReadOnlyList<TenantResponse>>.Success(tenants.Select(ToResponse).ToArray());
	}

	public async Task<Result<TenantResponse>> GetTenantAsync(Guid tenantId, CancellationToken cancellationToken)
	{
		var tenant = await _repository.FindTenantAsync(tenantId, cancellationToken);
		if (tenant is null)
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.NotFound, "Tenant was not found.");
		}

		return Result<TenantResponse>.Success(ToResponse(tenant));
	}

	public async Task<Result<TenantResponse>> UpdateTenantAsync(
		Guid tenantId,
		UpdateTenantRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null || string.IsNullOrWhiteSpace(request.Name) == true)
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.InvalidRequest, "Tenant name is required.");
		}

		var tenant = await _repository.FindTenantAsync(tenantId, cancellationToken);
		if (tenant is null)
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.NotFound, "Tenant was not found.");
		}

		tenant.Rename(request.Name);
		await _repository.SaveChangesAsync(cancellationToken);
		return Result<TenantResponse>.Success(ToResponse(tenant));
	}

	public async Task<Result<TenantResponse>> SetTenantStatusAsync(
		Guid tenantId,
		string status,
		CancellationToken cancellationToken)
	{
		if (Enum.TryParse<TenantStatus>(status, true, out var parsedStatus) == false
			|| Enum.IsDefined(parsedStatus) == false)
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.InvalidRequest, "Tenant status is invalid.");
		}

		var tenant = await _repository.FindTenantAsync(tenantId, cancellationToken);
		if (tenant is null)
		{
			return Failure<TenantResponse>(TenantManagementErrorCodes.NotFound, "Tenant was not found.");
		}

		tenant.ChangeStatus(parsedStatus);
		await _repository.SaveChangesAsync(cancellationToken);
		_logger.LogInformation(
			"Tenant status changed to {TenantStatus} for {TenantId}",
			parsedStatus,
			tenantId);
		return Result<TenantResponse>.Success(ToResponse(tenant));
	}

	public async Task<Result<IReadOnlyList<TenantMemberResponse>>> ListMembersAsync(
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		if (await _repository.FindTenantAsync(tenantId, cancellationToken) is null)
		{
			return Failure<IReadOnlyList<TenantMemberResponse>>(TenantManagementErrorCodes.NotFound, "Tenant was not found.");
		}

		var memberships = await _repository.ListMembershipsAsync(tenantId, cancellationToken);
		var members = new List<TenantMemberResponse>();
		foreach (var membership in memberships)
		{
			var user = await _users.FindByIdAsync(membership.PlatformUserId, cancellationToken);
			if (user is not null)
			{
				members.Add(ToMemberResponse(membership, user));
			}
		}

		return Result<IReadOnlyList<TenantMemberResponse>>.Success(members);
	}

	public async Task<Result<TenantMemberResponse>> GetMemberAsync(
		Guid tenantId,
		Guid membershipId,
		CancellationToken cancellationToken)
	{
		var membership = await _repository.FindMembershipByIdAsync(
			tenantId,
			membershipId,
			cancellationToken);
		if (membership is null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.NotFound, "Membership was not found.");
		}

		var user = await _users.FindByIdAsync(membership.PlatformUserId, cancellationToken);
		if (user is null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.NotFound, "Membership was not found.");
		}

		return Result<TenantMemberResponse>.Success(ToMemberResponse(membership, user));
	}

	public async Task<Result<TenantMemberResponse>> InviteMemberAsync(
		Guid tenantId,
		InviteTenantMemberRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null || Enum.TryParse<MembershipRole>(request.Role, true, out var role) == false
			|| Enum.IsDefined(role) == false)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.InvalidRequest, "A supported membership role is required.");
		}

		var tenant = await _repository.FindTenantAsync(tenantId, cancellationToken);
		if (tenant is null || tenant.Status != TenantStatus.Active)
		{
			return Failure<TenantMemberResponse>(
				TenantManagementErrorCodes.NotFound,
				"Active tenant was not found.");
		}

		PlatformUserDirectoryEntry? user;
		try
		{
			user = await _users.FindByPhoneNumberAsync(request.PhoneNumber, cancellationToken);
		}
		catch (ArgumentException)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.InvalidRequest, "Phone number is invalid.");
		}

		if (user is null || string.Equals(user.Status, "Active", StringComparison.Ordinal) == false)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.UserNotFound, "An active platform user with this phone number was not found.");
		}

		if (await _repository.FindMembershipAsync(tenantId, user.PlatformUserId, cancellationToken) is not null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.MembershipConflict, "A membership already exists for this user.");
		}

		var membership = TenantMembership.CreateInvited(
			tenantId,
			user.PlatformUserId,
			role,
			_clock.UtcNow);
		await _repository.AddMembershipAsync(membership, cancellationToken);
		await _repository.SaveChangesAsync(cancellationToken);
		_logger.LogInformation(
			"Tenant member invited {TenantId} {PlatformUserId} as {MembershipRole}",
			tenantId,
			user.PlatformUserId,
			role);
		return Result<TenantMemberResponse>.Success(ToMemberResponse(membership, user));
	}

	public async Task<Result<TenantMemberResponse>> AcceptInvitationAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		var membership = await _repository.FindMembershipAsync(tenantId, platformUserId, cancellationToken);
		if (membership is null || membership.Status != MembershipStatus.Invited)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.NotFound, "An active invitation was not found.");
		}

		var tenant = await _repository.FindTenantAsync(tenantId, cancellationToken);
		if (tenant is null || tenant.Status != TenantStatus.Active)
		{
			return Failure<TenantMemberResponse>(
				TenantManagementErrorCodes.TenantUnavailable,
				"Tenant is not active.");
		}

		var user = await _users.FindByIdAsync(platformUserId, cancellationToken);
		if (user is null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.UserNotFound, "Platform user was not found.");
		}

		membership.Activate();
		await _repository.SaveChangesAsync(cancellationToken);
		return Result<TenantMemberResponse>.Success(ToMemberResponse(membership, user));
	}

	public async Task<Result<TenantMemberResponse>> ChangeMemberRoleAsync(
		Guid tenantId,
		Guid membershipId,
		string role,
		CancellationToken cancellationToken)
	{
		if (Enum.TryParse<MembershipRole>(role, true, out var parsedRole) == false || Enum.IsDefined(parsedRole) == false)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.InvalidRequest, "Membership role is invalid.");
		}

		var membership = await _repository.FindMembershipByIdAsync(tenantId, membershipId, cancellationToken);
		if (membership is null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.NotFound, "Membership was not found.");
		}

		var user = await _users.FindByIdAsync(membership.PlatformUserId, cancellationToken);
		if (user is null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.UserNotFound, "Platform user was not found.");
		}

		if (membership.Role == MembershipRole.TenantAdmin
			&& membership.Status == MembershipStatus.Active
			&& parsedRole != MembershipRole.TenantAdmin
			&& await _repository.CountActiveTenantAdminsAsync(tenantId, cancellationToken) <= 1)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.LastTenantAdminRequired, "A Tenant must keep at least one active Tenant Admin.");
		}

		try
		{
			membership.ChangeRole(parsedRole);
		}
		catch (InvalidOperationException)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.InvalidRequest, "A revoked membership cannot be changed.");
		}

		await _repository.SaveChangesAsync(cancellationToken);
		_logger.LogInformation(
			"Tenant member role changed to {MembershipRole} for {TenantId} {PlatformUserId}",
			parsedRole,
			tenantId,
			membership.PlatformUserId);
		return Result<TenantMemberResponse>.Success(ToMemberResponse(membership, user));
	}

	public async Task<Result<TenantMemberResponse>> ChangeMemberStatusAsync(
		Guid tenantId,
		Guid membershipId,
		string status,
		CancellationToken cancellationToken)
	{
		if (Enum.TryParse<MembershipStatus>(status, true, out var parsedStatus) == false
			|| Enum.IsDefined(parsedStatus) == false)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.InvalidRequest, "Membership status is invalid.");
		}

		var membership = await _repository.FindMembershipByIdAsync(tenantId, membershipId, cancellationToken);
		if (membership is null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.NotFound, "Membership was not found.");
		}

		var user = await _users.FindByIdAsync(membership.PlatformUserId, cancellationToken);
		if (user is null)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.UserNotFound, "Platform user was not found.");
		}

		var removesActiveAdmin = membership.Role == MembershipRole.TenantAdmin
			&& membership.Status == MembershipStatus.Active
			&& parsedStatus != MembershipStatus.Active;
		if (removesActiveAdmin == true
			&& await _repository.CountActiveTenantAdminsAsync(tenantId, cancellationToken) <= 1)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.LastTenantAdminRequired, "A Tenant must keep at least one active Tenant Admin.");
		}

		try
		{
			ChangeStatus(membership, parsedStatus);
		}
		catch (InvalidOperationException)
		{
			return Failure<TenantMemberResponse>(TenantManagementErrorCodes.MembershipTransitionConflict, "Membership status transition is not allowed.");
		}

		await _repository.SaveChangesAsync(cancellationToken);
		_logger.LogInformation(
			"Tenant member status changed to {MembershipStatus} for {TenantId} {PlatformUserId}",
			parsedStatus,
			tenantId,
			membership.PlatformUserId);
		return Result<TenantMemberResponse>.Success(ToMemberResponse(membership, user));
	}

	private async Task<bool> IsPlatformAdminAsync(Guid platformUserId, CancellationToken cancellationToken)
	{
		if (platformUserId == Guid.Empty)
		{
			return false;
		}

		var roles = await _platformRoles.ReadRolesAsync(platformUserId, cancellationToken);
		return roles.Contains(PlatformRole.PlatformAdmin);
	}

	private static void ChangeStatus(TenantMembership membership, MembershipStatus status)
	{
		if (status == MembershipStatus.Active && membership.Status == MembershipStatus.Invited)
		{
			membership.Activate();
			return;
		}

		if (status == MembershipStatus.Active && membership.Status == MembershipStatus.Suspended)
		{
			membership.Reactivate();
			return;
		}

		if (status == MembershipStatus.Suspended)
		{
			membership.Suspend();
			return;
		}

		if (status == MembershipStatus.Revoked)
		{
			membership.Revoke();
			return;
		}

		throw new InvalidOperationException("Membership status transition is not allowed.");
	}

	private static TenantResponse ToResponse(Tenant tenant)
	{
		return new TenantResponse(tenant.Id, tenant.Code, tenant.Name, tenant.Status.ToString(), tenant.CreatedAtUtc);
	}

	private static TenantMemberResponse ToMemberResponse(TenantMembership membership, PlatformUserDirectoryEntry user)
	{
		return new TenantMemberResponse(
			membership.Id,
			membership.PlatformUserId,
			user.PhoneNumber,
			membership.Role.ToString(),
			membership.Status.ToString(),
			membership.CreatedAtUtc);
	}

	private static Result<TValue> Failure<TValue>(string code, string message)
	{
		return Result<TValue>.Failure(new Error(code, message));
	}
}
