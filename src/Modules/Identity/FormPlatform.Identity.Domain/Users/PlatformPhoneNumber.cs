using FormPlatform.Domain.Abstractions;

namespace FormPlatform.Identity.Domain.Users;

public sealed class PlatformPhoneNumber : ValueObject
{
	private PlatformPhoneNumber(string value)
	{
		Value = value;
		NormalizedValue = value;
	}

	public string Value { get; }
	public string NormalizedValue { get; }

	public static PlatformPhoneNumber Create(string? value)
	{
		if (string.IsNullOrWhiteSpace(value) == true)
		{
			throw new ArgumentException("Phone number is required.", nameof(value));
		}

		var normalizedValue = value.Trim();

		if (normalizedValue.Length != 10)
		{
			throw new ArgumentException(
				"Iranian mobile numbers must contain ten digits without the country or trunk prefix.",
				nameof(value));
		}

		if (normalizedValue[0] != '9')
		{
			throw new ArgumentException(
				"Iranian mobile numbers must start with 9.",
				nameof(value));
		}

		if (normalizedValue.Any(character => character < '0' || character > '9') == true)
		{
			throw new ArgumentException(
				"Iranian mobile numbers must contain ASCII digits only.",
				nameof(value));
		}

		return new PlatformPhoneNumber(normalizedValue);
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return NormalizedValue;
	}
}
