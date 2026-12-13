using FormPlatform.Identity.Domain.Sessions;

namespace FormPlatform.Identity.Application.Authentication;

public interface IAuthenticationSessionStore
{
	Task AddAsync(AuthenticationSession session, CancellationToken cancellationToken);
	Task<AuthenticationSessionState?> FindByRefreshTokenHashAsync(
		string refreshTokenHash,
		DateTime nowUtc,
		CancellationToken cancellationToken);
	Task<bool> SetScopeAndRefreshTokenAsync(
		Guid sessionId,
		Guid? tenantId,
		string? tenantRole,
		bool isPlatformAdminScope,
		string refreshTokenHash,
		DateTime issuedAtUtc,
		DateTime refreshTokenExpiresAtUtc,
		CancellationToken cancellationToken);
	Task<bool> RotateRefreshTokenAsync(
		Guid sessionId,
		string expectedRefreshTokenHash,
		string replacementRefreshTokenHash,
		DateTime replacementExpiresAtUtc,
		DateTime nowUtc,
		CancellationToken cancellationToken);
	Task RevokeAsync(Guid sessionId, DateTime revokedAtUtc, CancellationToken cancellationToken);
	Task RevokeAllAsync(Guid platformUserId, DateTime revokedAtUtc, CancellationToken cancellationToken);
}
