using FormPlatform.Domain.Abstractions;

namespace FormPlatform.Identity.Domain.Sessions;

public sealed class AuthenticationSession : Entity<Guid>
{
	private AuthenticationSession(Guid id, Guid platformUserId, DateTime createdAtUtc, DateTime expiresAtUtc) : base(id)
	{
		PlatformUserId = platformUserId;
		CreatedAtUtc = createdAtUtc;
		ExpiresAtUtc = expiresAtUtc;
	}

	private AuthenticationSession() : base(Guid.Empty)
	{
	}

	public Guid PlatformUserId { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime ExpiresAtUtc { get; private set; }
	public DateTime? RevokedAtUtc { get; private set; }

	public static AuthenticationSession Create(Guid platformUserId, DateTime createdAtUtc, DateTime expiresAtUtc)
	{
		if (platformUserId == Guid.Empty)
		{
			throw new ArgumentException("Platform user ID must be non-empty.", nameof(platformUserId));
		}

		if (expiresAtUtc <= createdAtUtc)
		{
			throw new ArgumentException("Session expiration must be after creation.", nameof(expiresAtUtc));
		}

		return new AuthenticationSession(Guid.NewGuid(), platformUserId, createdAtUtc, expiresAtUtc);
	}

	public void Revoke(DateTime revokedAtUtc)
	{
		if (revokedAtUtc < CreatedAtUtc)
		{
			throw new ArgumentOutOfRangeException(nameof(revokedAtUtc));
		}

		if (RevokedAtUtc is not null)
		{
			return;
		}

		RevokedAtUtc = revokedAtUtc;
	}
}
