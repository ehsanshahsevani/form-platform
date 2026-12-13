using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Contracts.Common;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.TenantManagement.Contracts.Common;
using FormPlatform.TenantManagement.Contracts.Memberships;
using FormPlatform.TenantManagement.Contracts.Tenants;

namespace FormPlatform.TenantManagement.Application.Tenants;

public sealed class TenantAccessService : ITenantAccessService
{
	private readonly ITenantMembershipReader _memberships;
	private readonly IPlatformRoleReader _platformRoles;
	private readonly IPlatformSessionTicketValidator _tickets;
	private readonly IManagementTokenIssuer _tokens;
	private readonly ITenantAdministrationService _tenantAdministration;

	public TenantAccessService(
		ITenantMembershipReader memberships,
		IPlatformRoleReader platformRoles,
		IPlatformSessionTicketValidator tickets,
		IManagementTokenIssuer tokens,
		ITenantAdministrationService tenantAdministration)
	{
		_memberships = memberships;
		_platformRoles = platformRoles;
		_tickets = tickets;
		_tokens = tokens;
		_tenantAdministration = tenantAdministration;
	}

	public async Task<Result<IReadOnlyList<TenantSelectionOption>>> ReadAvailableTenantsAsync(
		string selectionTicket,
		CancellationToken cancellationToken)
	{
		var validation = await _tickets.ValidateAsync(selectionTicket, cancellationToken);
		if (validation.Status != PlatformSessionTicketStatus.Valid || validation.Session is null)
		{
			return Result<IReadOnlyList<TenantSelectionOption>>.Failure(
				new Error(IdentityErrorCodes.InvalidSelectionTicket, "The selection ticket is invalid or expired."));
		}

		var memberships = await _memberships.ReadActiveMembershipsAsync(
			validation.Session.PlatformUserId,
			cancellationToken);
		var invitations = await _memberships.ReadInvitedMembershipsAsync(
			validation.Session.PlatformUserId,
			cancellationToken);
		var options = memberships
			.Concat(invitations)
			.Select(membership => new TenantSelectionOption(
				membership.TenantId,
				membership.TenantCode,
				membership.TenantName,
				membership.Role,
				membership.Status))
			.ToArray();
		return Result<IReadOnlyList<TenantSelectionOption>>.Success(options);
	}

	public async Task<Result<ManagementTokenSet>> SelectTenantAsync(
		TenantSelectionRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null || request.TenantId == Guid.Empty)
		{
			return InvalidSelection();
		}

		var validation = await _tickets.ValidateAsync(request.SelectionTicket, cancellationToken);
		if (validation.Status != PlatformSessionTicketStatus.Valid || validation.Session is null)
		{
			return InvalidSelection();
		}

		var memberships = await _memberships.ReadActiveMembershipsAsync(
			validation.Session.PlatformUserId,
			cancellationToken);
		var membership = memberships.SingleOrDefault(item => item.TenantId == request.TenantId);
		if (membership is null)
		{
			return Result<ManagementTokenSet>.Failure(
				new Error(TenantManagementErrorCodes.MembershipRequired, "The user is not an active member of the selected Tenant."));
		}

		var consumedTicket = await _tickets.ConsumeAsync(request.SelectionTicket, cancellationToken);
		if (consumedTicket.Status != PlatformSessionTicketStatus.Valid || consumedTicket.Session is null)
		{
			return InvalidSelection();
		}

		var tokenSet = await _tokens.IssueTenantScopedAsync(
			consumedTicket.Session,
			membership.TenantId,
			membership.Role.ToString(),
			cancellationToken);
		return Result<ManagementTokenSet>.Success(tokenSet);
	}

	public async Task<Result<ManagementTokenSet>> SelectPlatformScopeAsync(
		PlatformScopeSelectionRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null)
		{
			return InvalidSelection();
		}

		var validation = await _tickets.ValidateAsync(request.SelectionTicket, cancellationToken);
		if (validation.Status != PlatformSessionTicketStatus.Valid || validation.Session is null)
		{
			return InvalidSelection();
		}

		var roles = await _platformRoles.ReadRolesAsync(
			validation.Session.PlatformUserId,
			cancellationToken);
		if (roles.Contains(PlatformRole.PlatformAdmin) == false)
		{
			return Result<ManagementTokenSet>.Failure(
				new Error(TenantManagementErrorCodes.PlatformRoleRequired, "Platform Admin permission is required."));
		}

		var consumedTicket = await _tickets.ConsumeAsync(request.SelectionTicket, cancellationToken);
		if (consumedTicket.Status != PlatformSessionTicketStatus.Valid || consumedTicket.Session is null)
		{
			return InvalidSelection();
		}

		var tokenSet = await _tokens.IssuePlatformScopedAsync(consumedTicket.Session, cancellationToken);
		return Result<ManagementTokenSet>.Success(tokenSet);
	}

	public async Task<Result<ManagementTokenSet>> AcceptInvitationAsync(
		AcceptTenantInvitationRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null || request.TenantId == Guid.Empty)
		{
			return InvalidSelection();
		}

		var consumedTicket = await _tickets.ConsumeAsync(request.SelectionTicket, cancellationToken);
		if (consumedTicket.Status != PlatformSessionTicketStatus.Valid || consumedTicket.Session is null)
		{
			return InvalidSelection();
		}

		var accepted = await _tenantAdministration.AcceptInvitationAsync(
			request.TenantId,
			consumedTicket.Session.PlatformUserId,
			cancellationToken);
		if (accepted.IsSuccess == false)
		{
			var error = accepted.Error;
			if (error is null)
			{
				return Result<ManagementTokenSet>.Failure(
					new Error(TenantManagementErrorCodes.InvalidRequest, "The invitation could not be accepted."));
			}

			return Result<ManagementTokenSet>.Failure(error);
		}

		var tokenSet = await _tokens.IssueTenantScopedAsync(
			consumedTicket.Session,
			request.TenantId,
			accepted.Value.Role,
			cancellationToken);
		return Result<ManagementTokenSet>.Success(tokenSet);
	}

	private static Result<ManagementTokenSet> InvalidSelection()
	{
		return Result<ManagementTokenSet>.Failure(
			new Error(IdentityErrorCodes.InvalidSelectionTicket, "The selection ticket is invalid or expired."));
	}
}
