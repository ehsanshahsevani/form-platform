namespace FormPlatform.Identity.Infrastructure.Persistence;

public sealed class AuthenticationSessionRecord
{
	public Guid Id { get; set; }
	public Guid PlatformUserId { get; set; }
	public DateTime CreatedAtUtc { get; set; }
	public DateTime ExpiresAtUtc { get; set; }
	public DateTime? RevokedAtUtc { get; set; }
	public string? RefreshTokenHash { get; set; }
	public DateTime? RefreshTokenExpiresAtUtc { get; set; }
	public int RefreshTokenGeneration { get; set; }
	public Guid? ActiveTenantId { get; set; }
	public string? ActiveTenantRole { get; set; }
	public bool IsPlatformAdminScope { get; set; }
}
