namespace FormPlatform.Identity.Application.Passwords;

public sealed record PasswordCredentialState(
	Guid PlatformUserId,
	string PasswordHash,
	int FailedAccessCount,
	DateTime? LockoutEndUtc);
