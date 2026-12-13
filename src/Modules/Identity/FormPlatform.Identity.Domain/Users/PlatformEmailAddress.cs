using System.Net.Mail;
using FormPlatform.Domain.Abstractions;

namespace FormPlatform.Identity.Domain.Users;

public sealed class PlatformEmailAddress : ValueObject
{
	private PlatformEmailAddress(string value)
	{
		Value = value;
		NormalizedValue = value.ToUpperInvariant();
	}

	public string Value { get; }
	public string NormalizedValue { get; }

	public static PlatformEmailAddress Create(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException("Email is required.", nameof(value));
		}

		var normalizedValue = value.Trim();
		if (MailAddress.TryCreate(normalizedValue, out var parsedAddress) == false
			|| string.Equals(parsedAddress.Address, normalizedValue, StringComparison.OrdinalIgnoreCase) == false)
		{
			throw new ArgumentException("Email format is invalid.", nameof(value));
		}

		return new PlatformEmailAddress(normalizedValue);
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return NormalizedValue;
	}
}
