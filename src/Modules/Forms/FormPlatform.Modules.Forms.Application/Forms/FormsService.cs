using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Modules.Forms.Application.Common;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Modules.Forms.Contracts.Common;
using FormPlatform.Modules.Forms.Contracts.Forms;
using FormPlatform.Modules.Forms.Domain.Forms;

namespace FormPlatform.Modules.Forms.Application.Forms;

public sealed class FormsService(
	IFormsRepository repository,
	ITenantContext tenant,
	IClock clock,
	IFormSchemaValidator schemaValidator) : IFormsService
{
	public async Task<Result<FormResponse>> CreateAsync(CreateFormRequest request, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<FormResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		Form form;
		try
		{
			form = Form.Create(
				tenant.TenantId,
				request.Code,
				request.Name,
				request.Description,
				FormStatus.Draft,
				clock.UtcNow);
		}
		catch (ArgumentException)
		{
			return Result<FormResponse>.Failure(new Error(FormErrorCodes.Invalid, "The form data is invalid."));
		}

		await repository.AddAsync(form, cancellationToken);

		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<FormResponse>.Failure(ConcurrencyError());
		}
		catch (PersistenceConstraintException)
		{
			return Result<FormResponse>.Failure(ConflictError());
		}

		return Result<FormResponse>.Success(Map(form));
	}

	public async Task<Result<FormResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<FormResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(id, tenant.TenantId, cancellationToken);
		if (form is null)
		{
			return Result<FormResponse>.Failure(NotFoundError());
		}

		return Result<FormResponse>.Success(Map(form));
	}

	public async Task<Result<IReadOnlyList<FormResponse>>> ListAsync(CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<IReadOnlyList<FormResponse>>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var forms = await repository.ListAsync(tenant.TenantId, cancellationToken);
		var responses = forms.Select(Map).ToList();
		return Result<IReadOnlyList<FormResponse>>.Success(responses);
	}

	public async Task<Result<VersionResponse>> GetVersionAsync(Guid formId, Guid versionId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> GetPublicVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken)
	{
		var version = await repository.GetPublishedPublicVersionAsync(formId, versionId, cancellationToken);
		if (version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> GetAuthenticatedIntegrationVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);

		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null
			|| form.Status != FormStatus.Active
			|| version is null
			|| version.Status != FormVersionStatus.Published
			|| version.AccessMode != FormAccessMode.AuthenticatedIntegration)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> CreateVersionAsync(
		Guid formId,
		string? schema,
		string accessMode,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		if (form is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		if (Enum.TryParse<FormAccessMode>(accessMode, true, out var parsedAccessMode) == false
			|| Enum.IsDefined(parsedAccessMode) == false)
		{
			return Result<VersionResponse>.Failure(
				new Error(FormErrorCodes.Invalid, "The form access mode is invalid."));
		}

		if (schema is not null)
		{
			var validation = schemaValidator.ValidateDraft(schema);
			if (validation.IsValid == false)
			{
				return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
			}
		}

		var version = form.CreateDraftVersion(clock.UtcNow, parsedAccessMode);
		if (schema is not null)
		{
			version.UpdateSchema(schema);
		}

		repository.AddVersion(version);
		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(ConcurrencyError());
		}
		catch (PersistenceConstraintException)
		{
			return Result<VersionResponse>.Failure(ConflictError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> UpdateVersionAsync(
		Guid formId,
		Guid versionId,
		string? schema,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		if (version.Status != FormVersionStatus.Draft)
		{
			return Result<VersionResponse>.Failure(InvalidTransitionError());
		}

		var validation = schemaValidator.ValidateDraft(schema);
		if (validation.IsValid == false)
		{
			return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
		}

		version.UpdateSchema(schema ?? string.Empty);
		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(VersionConcurrencyError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> PublishAsync(Guid formId, Guid versionId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		var validation = schemaValidator.ValidateForPublish(version.Schema);
		if (validation.IsValid == false)
		{
			return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
		}
		try
		{
			var publishedAtUtc = clock.UtcNow;
			version.Publish(publishedAtUtc);
			form.Activate(publishedAtUtc);
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (InvalidOperationException)
		{
			return Result<VersionResponse>.Failure(InvalidTransitionError());
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(ConcurrencyError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	private static Error NotFoundError()
	{
		return new Error(FormErrorCodes.NotFound, "The requested form or version was not found.");
	}

	private static Error ToSchemaError(IReadOnlyList<SchemaValidationIssue> errors)
	{
		var details = errors
			.Select(error => new ErrorDetail(error.Code, error.Path, error.Message))
			.ToArray();
		return new Error(FormErrorCodes.InvalidSchema, "The form schema is invalid.", details);
	}

	private static Error ConcurrencyError()
	{
		return new Error(FormErrorCodes.ConcurrencyConflict, "The form changed concurrently. Reload and retry.");
	}

	private static Error VersionConcurrencyError()
	{
		return new Error(FormErrorCodes.ConcurrencyConflict, "The form version changed concurrently. Reload and retry.");
	}

	private static Error InvalidTransitionError()
	{
		return new Error(FormErrorCodes.InvalidTransition, "The version cannot be changed in its current state.");
	}

	private static Error ConflictError()
	{
		return new Error(FormErrorCodes.Conflict, "A unique form code or version number is already in use.");
	}

	private static FormResponse Map(Form form)
	{
		return new FormResponse(
			form.Id,
			form.TenantId,
			form.Code,
			form.Name,
			form.Description,
			form.Status.ToString(),
			form.CreatedAtUtc,
			form.UpdatedAtUtc);
	}

	private static VersionResponse Map(FormVersion version)
	{
		return new VersionResponse(
			version.Id,
			version.FormId,
			version.VersionNumber,
			version.SchemaVersion,
			version.Status.ToString(),
			version.AccessMode.ToString(),
			version.Schema,
			version.CreatedAtUtc,
			version.PublishedAtUtc);
	}
}
