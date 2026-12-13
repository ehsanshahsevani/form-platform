using FormPlatform.Identity.Contracts.Authentication;
using System.Text.Json.Serialization;

namespace FormPlatform.Identity.Contracts.Users;

[JsonConverter(typeof(JsonStringEnumConverter<PlatformRole>))]
public enum PlatformRole
{
	PlatformAdmin = 1
}

public interface IPlatformRoleReader
{
	Task<IReadOnlyCollection<PlatformRole>> ReadRolesAsync(
		Guid platformUserId,
		CancellationToken cancellationToken);
}

public interface IPlatformSessionTicketValidator
{
	Task<PlatformSessionTicketValidation> ValidateAsync(
		string selectionTicket,
		CancellationToken cancellationToken);

	Task<PlatformSessionTicketValidation> ConsumeAsync(
		string selectionTicket,
		CancellationToken cancellationToken);
}

public interface IManagementScopeAccessChecker
{
	Task<bool> HasActiveTenantScopeAsync(
		Guid platformUserId,
		Guid tenantId,
		string tenantRole,
		CancellationToken cancellationToken);

	Task<bool> HasPlatformAdminScopeAsync(
		Guid platformUserId,
		CancellationToken cancellationToken);
}

public interface IManagementTokenIssuer
{
	Task<ManagementTokenSet> IssueTenantScopedAsync(
		AuthenticatedPlatformSession session,
		Guid tenantId,
		string tenantRole,
		CancellationToken cancellationToken);

	Task<ManagementTokenSet> IssuePlatformScopedAsync(
		AuthenticatedPlatformSession session,
		CancellationToken cancellationToken);

	Task<ManagementTokenSet> RotateTenantScopedAsync(
		AuthenticatedPlatformSession session,
		Guid tenantId,
		string tenantRole,
		string expectedRefreshTokenHash,
		CancellationToken cancellationToken);

	Task<ManagementTokenSet> RotatePlatformScopedAsync(
		AuthenticatedPlatformSession session,
		string expectedRefreshTokenHash,
		CancellationToken cancellationToken);
}
