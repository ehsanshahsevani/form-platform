namespace FormPlatform.Identity.Application.Authentication;

public sealed record AuthenticationSessionState(
	Guid SessionId,
	Guid PlatformUserId,
	DateTime CreatedAtUtc,
	DateTime ExpiresAtUtc,
	DateTime? RevokedAtUtc,
	int RefreshTokenGeneration,
	Guid? ActiveTenantId,
	string? ActiveTenantRole,
	bool IsPlatformAdminScope,
	bool IsRefreshTokenReused = false);
