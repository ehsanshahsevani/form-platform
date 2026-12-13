using FormPlatform.Identity.Application.Otp;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class EfOtpChallengeStore(IdentityDbContext db) : IOtpChallengeStore
{
	public async Task AddAsync(OtpChallengeState challenge, CancellationToken cancellationToken)
	{
		var record = new OtpChallengeRecord
		{
			Id = challenge.Id,
			NormalizedPhoneNumber = challenge.PhoneNumber,
			Purpose = challenge.Purpose,
			CodeHash = challenge.CodeHash,
			Salt = challenge.Salt,
			CreatedAtUtc = challenge.CreatedAtUtc,
			ExpiresAtUtc = challenge.ExpiresAtUtc,
			ConsumedAtUtc = challenge.ConsumedAtUtc,
			FailedAttempts = challenge.FailedAttempts
		};

		await db.OtpChallenges.AddAsync(record, cancellationToken);
		await db.SaveChangesAsync(cancellationToken);
	}

	public async Task<OtpChallengeState?> FindAsync(
		Guid challengeId,
		CancellationToken cancellationToken)
	{
		var challenge = await db.OtpChallenges
			.Where(item => item.Id == challengeId)
			.SingleOrDefaultAsync(cancellationToken);

		if (challenge is null)
		{
			return null;
		}

		return Map(challenge);
	}

	public async Task<bool> TryConsumeAsync(
		Guid challengeId,
		string expectedCodeHash,
		DateTime nowUtc,
		int maximumAttempts,
		CancellationToken cancellationToken)
	{
		var updatedRows = await db.OtpChallenges
			.Where(challenge => challenge.Id == challengeId)
			.Where(challenge => challenge.CodeHash == expectedCodeHash)
			.Where(challenge => challenge.ConsumedAtUtc == null)
			.Where(challenge => challenge.ExpiresAtUtc > nowUtc)
			.Where(challenge => challenge.FailedAttempts < maximumAttempts)
			.ExecuteUpdateAsync(
				updates => updates.SetProperty(challenge => challenge.ConsumedAtUtc, nowUtc),
				cancellationToken);

		return updatedRows == 1;
	}

	public async Task RecordFailureAsync(
		Guid challengeId,
		int maximumAttempts,
		CancellationToken cancellationToken)
	{
		await db.OtpChallenges
			.Where(challenge => challenge.Id == challengeId)
			.Where(challenge => challenge.ConsumedAtUtc == null)
			.Where(challenge => challenge.FailedAttempts < maximumAttempts)
			.ExecuteUpdateAsync(
				updates => updates.SetProperty(
					challenge => challenge.FailedAttempts,
					challenge => challenge.FailedAttempts + 1),
				cancellationToken);
	}

	public async Task<int> CountRecentAsync(
		string phoneNumber,
		string purpose,
		DateTime notBeforeUtc,
		CancellationToken cancellationToken)
	{
		return await db.OtpChallenges
			.Where(challenge => challenge.NormalizedPhoneNumber == phoneNumber)
			.Where(challenge => challenge.Purpose == purpose)
			.Where(challenge => challenge.CreatedAtUtc >= notBeforeUtc)
			.CountAsync(cancellationToken);
	}

	private static OtpChallengeState Map(OtpChallengeRecord challenge)
	{
		return new OtpChallengeState(
			challenge.Id,
			challenge.NormalizedPhoneNumber,
			challenge.Purpose,
			challenge.CodeHash,
			challenge.Salt,
			challenge.CreatedAtUtc,
			challenge.ExpiresAtUtc,
			challenge.ConsumedAtUtc,
			challenge.FailedAttempts);
	}
}
