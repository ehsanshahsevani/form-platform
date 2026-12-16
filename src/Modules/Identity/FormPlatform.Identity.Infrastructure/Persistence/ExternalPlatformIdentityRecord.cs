namespace FormPlatform.Identity.Infrastructure.Persistence;

public sealed class ExternalPlatformIdentityRecord
{
	public Guid Id { get; set; }
	public string Issuer { get; set; } = string.Empty;
	public string Subject { get; set; } = string.Empty;
	public Guid PlatformUserId { get; set; }
	public DateTime LinkedAtUtc { get; set; }
}
