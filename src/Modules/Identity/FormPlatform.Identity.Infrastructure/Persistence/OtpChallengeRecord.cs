namespace FormPlatform.Identity.Infrastructure.Persistence;

public sealed class OtpChallengeRecord
{
	public Guid Id { get; set; }
	public string NormalizedPhoneNumber { get; set; } = string.Empty;
	public string Purpose { get; set; } = string.Empty;
	public string CodeHash { get; set; } = string.Empty;
	public byte[] Salt { get; set; } = [];
	public DateTime CreatedAtUtc { get; set; }
	public DateTime ExpiresAtUtc { get; set; }
	public DateTime? ConsumedAtUtc { get; set; }
	public int FailedAttempts { get; set; }
}
