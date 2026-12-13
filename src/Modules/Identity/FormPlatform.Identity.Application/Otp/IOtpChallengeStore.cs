namespace FormPlatform.Identity.Application.Otp;

public interface IOtpChallengeStore
{
	Task AddAsync(OtpChallengeState challenge, CancellationToken cancellationToken);
	Task<OtpChallengeState?> FindAsync(Guid challengeId, CancellationToken cancellationToken);
	Task<bool> TryConsumeAsync(Guid challengeId, string expectedCodeHash, DateTime nowUtc, int maximumAttempts, CancellationToken cancellationToken);
	Task RecordFailureAsync(Guid challengeId, int maximumAttempts, CancellationToken cancellationToken);
	Task<int> CountRecentAsync(string phoneNumber, string purpose, DateTime notBeforeUtc, CancellationToken cancellationToken);
}
