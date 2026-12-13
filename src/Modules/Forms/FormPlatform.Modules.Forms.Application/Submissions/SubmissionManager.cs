using System.Text.Json;
using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Modules.Forms.Contracts.Common;
using FormPlatform.Modules.Forms.Contracts.Forms;
using FormPlatform.Modules.Forms.Domain.Forms;
using FormPlatform.Modules.Forms.Domain.Submissions;

namespace FormPlatform.Modules.Forms.Application.Submissions;

public sealed class SubmissionManager(
	ISubmissionRepository submissions,
	IFormsRepository forms,
	ITenantContext tenant,
	IExternalRespondentContext respondent,
	IClock clock,
	IFormSchemaValidator schemaValidator,
	SubmissionDataValidator dataValidator) : ISubmissionManager
{
	public async Task<Result<SubmissionResponse>> CreateAsync(Guid formId, Guid versionId, string dataJson, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false
			|| tenant.TenantId == Guid.Empty
			|| respondent.IsAuthenticated == false
			|| respondent.TenantId != tenant.TenantId
			|| respondent.IntegrationId is null
			|| string.IsNullOrWhiteSpace(respondent.ExternalSubjectId) == true
			|| string.IsNullOrWhiteSpace(respondent.Issuer) == true
			|| respondent.CanCreateSubmission == false)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.RespondentNotAuthorized, "A valid Integration respondent context is required."));
		}

		var form = await forms.GetAsync(formId, tenant.TenantId, cancellationToken);
		if (form is null || form.Status != FormStatus.Active)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.NotFound, "The requested form or version was not found."));
		}

		var version = form.Versions.SingleOrDefault(item => item.Id == versionId);
		if (version is null)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.NotFound, "The requested form or version was not found."));
		}

		if (version.Status != FormVersionStatus.Published)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.VersionNotPublished, "Submissions are accepted only for published versions."));
		}

		if (version.AccessMode != FormAccessMode.AuthenticatedIntegration)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.NotFound, "The requested form or version was not found."));
		}

		return await ValidateAndCreateAsync(
			version,
			dataJson,
			respondent.ExternalSubjectId,
			respondent.IntegrationId,
			respondent.Issuer,
			cancellationToken);
	}

	public async Task<Result<SubmissionResponse>> CreatePublicAsync(
		Guid formId,
		Guid versionId,
		string dataJson,
		CancellationToken cancellationToken)
	{
		var version = await forms.GetPublishedPublicVersionAsync(formId, versionId, cancellationToken);
		if (version is null)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.NotFound, "The requested form or version was not found."));
		}

		return await ValidateAndCreateAsync(version, dataJson, null, null, null, cancellationToken);
	}

	private async Task<Result<SubmissionResponse>> ValidateAndCreateAsync(
		FormVersion version,
		string dataJson,
		string? externalSubjectId,
		Guid? integrationId,
		string? issuer,
		CancellationToken cancellationToken)
	{
		var schemaResult = schemaValidator.ValidateForPublish(version.Schema);
		if (schemaResult.IsValid == false || schemaResult.Schema is null)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.PublishedSchemaInvalid, "The published form schema is invalid."));
		}

		var validationErrors = dataValidator.Validate(schemaResult.Schema, dataJson);
		if (validationErrors.Count > 0)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.InvalidData, "Submission data does not match the published form fields.", validationErrors));
		}

		Submission submission;
		try
		{
			submission = Submission.Create(
				version.TenantId,
				version.FormId,
				version.Id,
				dataJson,
				clock.UtcNow,
				externalSubjectId,
				integrationId,
				issuer);
		}
		catch (ArgumentException)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.InvalidData, "Submission data must be valid JSON."));
		}

		submissions.Add(submission);
		await submissions.SaveChangesAsync(cancellationToken);
		return Result<SubmissionResponse>.Success(Map(submission));
	}

	public async Task<Result<SubmissionResponse>> GetAsync(Guid submissionId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<SubmissionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var submission = await submissions.GetByIdAsync(submissionId, tenant.TenantId, cancellationToken);
		if (submission is null)
		{
			return Result<SubmissionResponse>.Failure(new Error(SubmissionErrorCodes.NotFound, "The requested submission was not found."));
		}

		return Result<SubmissionResponse>.Success(Map(submission));
	}

	public async Task<Result<IReadOnlyList<SubmissionResponse>>> ListByFormAsync(Guid formId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<IReadOnlyList<SubmissionResponse>>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await forms.GetAsync(formId, tenant.TenantId, cancellationToken);
		if (form is null)
		{
			return Result<IReadOnlyList<SubmissionResponse>>.Failure(new Error(SubmissionErrorCodes.NotFound, "The requested form was not found."));
		}

		var items = await submissions.ListByFormAsync(formId, tenant.TenantId, cancellationToken);
		return Result<IReadOnlyList<SubmissionResponse>>.Success(items.Select(Map).ToList());
	}

	private static SubmissionResponse Map(Submission submission)
	{
		using var document = JsonDocument.Parse(submission.DataJson);
		return new SubmissionResponse(
			submission.Id,
			submission.TenantId,
			submission.FormId,
			submission.FormVersionId,
			document.RootElement.Clone(),
			submission.ExternalSubjectId,
			submission.IntegrationId,
			submission.Issuer,
			submission.CreatedAtUtc);
	}
}
