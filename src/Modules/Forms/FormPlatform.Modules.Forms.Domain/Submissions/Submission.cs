using System.Text.Json;
using FormPlatform.Domain.Abstractions;

namespace FormPlatform.Modules.Forms.Domain.Submissions;

public sealed class Submission : AggregateRoot<Guid>
{
	private Submission(
		Guid id,
		Guid tenantId,
		Guid formId,
		Guid formVersionId,
		string dataJson,
		string? externalSubjectId,
		Guid? integrationId,
		string? issuer,
		DateTime createdAtUtc) : base(id)
	{
		TenantId = tenantId;
		FormId = formId;
		FormVersionId = formVersionId;
		DataJson = dataJson;
		ExternalSubjectId = externalSubjectId;
		IntegrationId = integrationId;
		Issuer = issuer;
		CreatedAtUtc = createdAtUtc;
	}

	private Submission() : base(Guid.Empty)
	{
		DataJson = string.Empty;
	}

	public Guid TenantId { get; private set; }
	public Guid FormId { get; private set; }
	public Guid FormVersionId { get; private set; }
	public string DataJson { get; private set; }
	public string? ExternalSubjectId { get; private set; }
	public Guid? IntegrationId { get; private set; }
	public string? Issuer { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }

	public static Submission Create(
		Guid tenantId,
		Guid formId,
		Guid formVersionId,
		string? dataJson,
		DateTime createdAtUtc,
		string? externalSubjectId = null,
		Guid? integrationId = null,
		string? issuer = null)
	{
		if (tenantId == Guid.Empty)
		{
			throw new ArgumentException("A valid tenant is required.", nameof(tenantId));
		}

		if (formId == Guid.Empty)
		{
			throw new ArgumentException("A valid form is required.", nameof(formId));
		}

		if (formVersionId == Guid.Empty)
		{
			throw new ArgumentException("A valid form version is required.", nameof(formVersionId));
		}

		if (string.IsNullOrWhiteSpace(dataJson) == true)
		{
			throw new ArgumentException("Submission data is required.", nameof(dataJson));
		}

		var hasExternalSubject = string.IsNullOrWhiteSpace(externalSubjectId) == false;
		var hasIntegration = integrationId.HasValue == true && integrationId.Value != Guid.Empty;
		var hasIssuer = string.IsNullOrWhiteSpace(issuer) == false;

		if (hasExternalSubject != hasIntegration || hasExternalSubject != hasIssuer)
		{
			throw new ArgumentException("External respondent identity must be complete.", nameof(externalSubjectId));
		}

		try
		{
			using var document = JsonDocument.Parse(dataJson);
		}
		catch (JsonException exception)
		{
			throw new ArgumentException("Submission data must be valid JSON.", nameof(dataJson), exception);
		}

		return new Submission(
			Guid.NewGuid(),
			tenantId,
			formId,
			formVersionId,
			dataJson,
			hasExternalSubject ? externalSubjectId?.Trim() : null,
			hasIntegration ? integrationId : null,
			hasIssuer ? issuer?.Trim() : null,
			createdAtUtc);
	}
}
