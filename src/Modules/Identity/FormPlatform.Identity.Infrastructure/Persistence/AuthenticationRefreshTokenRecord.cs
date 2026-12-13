namespace FormPlatform.Identity.Infrastructure.Persistence;

public sealed class AuthenticationRefreshTokenRecord
{
	public Guid Id { get; set; }
	public Guid SessionId { get; set; }
	public string TokenHash { get; set; } = string.Empty;
	public DateTime CreatedAtUtc { get; set; }
	public DateTime ExpiresAtUtc { get; set; }
	public DateTime? ConsumedAtUtc { get; set; }
	public DateTime? RevokedAtUtc { get; set; }
}
