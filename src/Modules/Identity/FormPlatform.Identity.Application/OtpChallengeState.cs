namespace FormPlatform.Identity.Application;

public sealed record OtpChallengeState(
	Guid Id,
	string PhoneNumber,
	string Purpose,
	string CodeHash,
	byte[] Salt,
	DateTime CreatedAtUtc,
	DateTime ExpiresAtUtc,
	DateTime? ConsumedAtUtc,
	int FailedAttempts);
