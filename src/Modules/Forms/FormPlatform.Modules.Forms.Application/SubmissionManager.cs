using System.Text.Json;
using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Modules.Forms.Contracts;
using FormPlatform.Modules.Forms.Contracts.Errors;
using FormPlatform.Modules.Forms.Domain;
using FormPlatform.Modules.Forms.Application.Schema;

namespace FormPlatform.Modules.Forms.Application;

public sealed class SubmissionManager(
	ISubmissionRepository submissions,
	IFormsRepository forms,
	ITenantContext tenant,
	IClock clock,
	IFormSchemaValidator schemaValidator,
	SubmissionDataValidator dataValidator) : ISubmissionManager
{
	public async Task<Result<SubmissionResponse>> CreateAsync(Guid formId, Guid versionId, string dataJson, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<SubmissionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await forms.GetAsync(formId, tenant.TenantId, cancellationToken);
		if (form is null)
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
			submission = Submission.Create(tenant.TenantId, formId, versionId, dataJson, clock.UtcNow);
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
			submission.CreatedAtUtc);
	}
}
