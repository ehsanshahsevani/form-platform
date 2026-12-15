using FormPlatform.Modules.Forms.Domain.Submissions;
using Xunit;

namespace FormPlatform.Modules.Forms.UnitTests;

public sealed class SubmissionTests
{
	private static readonly DateTime CreatedAtUtc = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

	[Fact]
	public void Creates_anonymous_submission_without_respondent_identity()
	{
		var submission = Submission.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			Guid.NewGuid(),
			"{}",
			CreatedAtUtc);

		Assert.Null(submission.ExternalSubjectId);
		Assert.Null(submission.IntegrationId);
		Assert.Null(submission.Issuer);
	}

	[Fact]
	public void Platform_form_submission_retains_respondent_tenant_ownership()
	{
		var tenantId = Guid.NewGuid();
		var submission = Submission.Create(
			tenantId,
			Guid.NewGuid(),
			Guid.NewGuid(),
			"{}",
			CreatedAtUtc);

		Assert.Equal(tenantId, submission.TenantId);
	}

	[Fact]
	public void Creates_submission_with_complete_external_identity()
	{
		var integrationId = Guid.NewGuid();
		var submission = Submission.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			Guid.NewGuid(),
			"{}",
			CreatedAtUtc,
			" respondent-123 ",
			integrationId,
			" https://issuer.example ");

		Assert.Equal("respondent-123", submission.ExternalSubjectId);
		Assert.Equal(integrationId, submission.IntegrationId);
		Assert.Equal("https://issuer.example", submission.Issuer);
	}

	[Fact]
	public void Rejects_partial_external_identity()
	{
		Assert.Throws<ArgumentException>(
			() => Submission.Create(
				Guid.NewGuid(),
				Guid.NewGuid(),
				Guid.NewGuid(),
				"{}",
				CreatedAtUtc,
				"respondent-123"));
	}

	[Fact]
	public void Rejects_empty_integration_id_for_external_identity()
	{
		Assert.Throws<ArgumentException>(
			() => Submission.Create(
				Guid.NewGuid(),
				Guid.NewGuid(),
				Guid.NewGuid(),
				"{}",
				CreatedAtUtc,
				"respondent-123",
				Guid.Empty,
				"https://issuer.example"));
	}
}
