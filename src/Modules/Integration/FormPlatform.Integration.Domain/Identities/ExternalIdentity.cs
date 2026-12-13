using FormPlatform.Domain.Abstractions;

namespace FormPlatform.Integration.Domain.Identities;

public sealed class ExternalIdentity : ValueObject
{
	private ExternalIdentity(Guid integrationId, string externalSubjectId)
	{
		IntegrationId = integrationId;
		ExternalSubjectId = externalSubjectId;
	}

	public Guid IntegrationId { get; }
	public string ExternalSubjectId { get; }

	public static ExternalIdentity Create(Guid integrationId, string? externalSubjectId)
	{
		if (integrationId == Guid.Empty)
		{
			throw new ArgumentException("Integration ID must be non-empty.", nameof(integrationId));
		}

		if (string.IsNullOrWhiteSpace(externalSubjectId))
		{
			throw new ArgumentException("External subject ID is required.", nameof(externalSubjectId));
		}

		return new ExternalIdentity(integrationId, externalSubjectId);
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return IntegrationId;
		yield return ExternalSubjectId;
	}
}
