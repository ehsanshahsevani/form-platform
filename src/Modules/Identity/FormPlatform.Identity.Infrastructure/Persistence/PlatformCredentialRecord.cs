namespace FormPlatform.Identity.Infrastructure.Persistence;

public sealed class PlatformCredentialRecord
{
	public Guid PlatformUserId { get; set; }
	public string PasswordHash { get; set; } = string.Empty;
	public int FailedAccessCount { get; set; }
	public DateTime? LockoutEndUtc { get; set; }
	public DateTime UpdatedAtUtc { get; set; }
}
