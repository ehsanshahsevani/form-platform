namespace FormPlatform.Identity.Application;

public sealed record PasswordCredentialState(
	Guid PlatformUserId,
	string PasswordHash,
	int FailedAccessCount,
	DateTime? LockoutEndUtc);
