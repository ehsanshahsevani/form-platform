using FormPlatform.Domain.Abstractions;
using FormPlatform.Identity.Domain.Common;
using FormPlatform.Identity.Domain.Credentials;

namespace FormPlatform.Identity.Domain.Users;

public sealed class PlatformUser : AggregateRoot<Guid>
{
	private PlatformUser(
		Guid id,
		PlatformPhoneNumber phoneNumber,
		PlatformEmailAddress email,
		DateTime nowUtc) : base(id)
	{
		PhoneNumber = phoneNumber;
		Email = email;
		Status = PlatformUserStatus.Active;
		CredentialState = PlatformCredentialState.NotConfigured;
		CreatedAtUtc = nowUtc;
		UpdatedAtUtc = nowUtc;
	}

	private PlatformUser() : base(Guid.Empty)
	{
		PhoneNumber = PlatformPhoneNumber.Create("9000000000");
		Email = PlatformEmailAddress.Create("uninitialized@example.invalid");
	}

	public PlatformPhoneNumber PhoneNumber { get; private set; }
	public string NormalizedPhoneNumber
	{
		get
		{
			return PhoneNumber.NormalizedValue;
		}
	}

	public PlatformEmailAddress Email { get; private set; }
	public string NormalizedEmail
	{
		get
		{
			return Email.NormalizedValue;
		}
	}

	public PlatformCredentialState CredentialState { get; private set; }
	public PlatformUserStatus Status { get; private set; }
	public DateTime? EmailVerifiedAtUtc { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime UpdatedAtUtc { get; private set; }

	public static PlatformUser Create(
		PlatformPhoneNumber? phoneNumber,
		PlatformEmailAddress? email,
		DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(phoneNumber);
		ArgumentNullException.ThrowIfNull(email);

		return new PlatformUser(Guid.NewGuid(), phoneNumber, email, nowUtc);
	}

	public void Disable(DateTime nowUtc)
	{
		if (Status == PlatformUserStatus.Disabled)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		Status = PlatformUserStatus.Disabled;
		UpdatedAtUtc = nowUtc;
	}

	public void Activate(DateTime nowUtc)
	{
		if (Status == PlatformUserStatus.Active)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		Status = PlatformUserStatus.Active;
		UpdatedAtUtc = nowUtc;
	}

	public void ChangeEmail(PlatformEmailAddress email, DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(email);

		if (Email.Equals(email) == true)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		Email = email;
		EmailVerifiedAtUtc = null;
		UpdatedAtUtc = nowUtc;
	}

	public void VerifyEmail(DateTime nowUtc)
	{
		if (EmailVerifiedAtUtc is not null)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		EmailVerifiedAtUtc = nowUtc;
		UpdatedAtUtc = nowUtc;
	}

	public void MarkCredentialConfigured(DateTime nowUtc)
	{
		ValidateUpdateTime(nowUtc);
		CredentialState = PlatformCredentialState.Configured;
		UpdatedAtUtc = nowUtc;
	}

	public void RequireCredentialReset(DateTime nowUtc)
	{
		if (CredentialState == PlatformCredentialState.NotConfigured)
		{
			throw new InvalidOperationException("A credential must be configured before requiring a reset.");
		}

		ValidateUpdateTime(nowUtc);
		CredentialState = PlatformCredentialState.ResetRequired;
		UpdatedAtUtc = nowUtc;
	}

	private void ValidateUpdateTime(DateTime nowUtc)
	{
		if (nowUtc < UpdatedAtUtc)
		{
			throw new ArgumentOutOfRangeException(nameof(nowUtc), "Update time cannot precede the previous update.");
		}

		UpdatedAtUtc = nowUtc;
	}
}
